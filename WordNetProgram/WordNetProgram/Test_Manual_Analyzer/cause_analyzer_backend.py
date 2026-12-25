# ==========================================
# CAUSE SENTENCE ANALYZER BACKEND (verbs)
# "X ทำให้ Y" / "X causes Y"
# Built from the Part-Of analyzer backend (part_of_analyzer_backend.py):
#   up   = Causes    (WordNet ">" pointer: what X causes, e.g. kill > die)
#   down = CausedBy  (built from Causes: what causes X)
# X causes Y  <=>  Y is one step up from X (DIRECT cause only: MAX_CAUSE_HOPS = 1).
# The graph is drawn upside down (rankdir=BT) so causers are on top and effects below,
# like the Cause-Effect graph viewer; arrows still point causer -> effect.
# Same command-line / server protocol as the other analyzers, so the C# form works the same way.
# ==========================================
import base64
from collections import deque
import difflib
import io
import json
import graphviz
import os
import time
import traceback
import re
import sys


# ==========================================
# IN-MEMORY GRAPH CACHE (used by --server mode)
# The JSON is parsed once and reused until the file changes on disk.
# ==========================================
_DATA_CACHE = {"key": None, "data": None}
_VOCAB_CACHE = {"id": None, "vocab": None}


def get_data_dict(filename):
    try:
        st = os.stat(filename)
    except OSError:
        return None
    key = (os.path.abspath(filename), st.st_mtime, st.st_size)
    if _DATA_CACHE["key"] != key:
        raw = load_json_data(filename)
        if not raw:
            return None
        data = {item["Offset"]: item for item in raw}
        ensure_caused_by(data)
        _DATA_CACHE["data"] = data
        _DATA_CACHE["key"] = key
    return _DATA_CACHE["data"]


def load_json_data(filename):
    if not os.path.exists(filename):
        print(f"Error: Could not find {filename}")
        return None
    with open(filename, 'r', encoding='utf-8') as f:
        return json.load(f)


_INDEX_CACHE = {"id": None, "index": None}

# Thai words written in front of a verb to make it a noun: การฆ่า -> ฆ่า, ความตาย -> ตาย
THAI_NAME_PREFIXES = sorted(["การ", "ความ"], key=len, reverse=True)


def strip_thai_prefix(word):
    w = word.replace("_", " ").strip()
    for prefix in THAI_NAME_PREFIXES:
        if w.startswith(prefix) and len(w) > len(prefix):
            return w[len(prefix):].strip()
    return w


# WordNet stores Cause only one way (">" = this verb causes Target, e.g. kill > die).
# If the JSON has no "CausedBy" lists, build them here.
def ensure_caused_by(data):
    if any(entry.get("CausedBy") for entry in data.values()):
        return
    for entry in data.values():
        entry["CausedBy"] = []
    for off, entry in data.items():
        for c in entry.get("Causes", []):
            effect = data.get(c.get("Target"))
            if effect is not None:
                effect["CausedBy"].append({"Target": off, "POS": entry.get("SynsetType", "v"), "SourceTarget": "0000"})


def short_name(data_dict, offset):
    e = data_dict.get(offset, {})
    th = e.get("ThaiWords", [])
    en = e.get("Words", [offset])
    return f"{th[0]} ({en[0]})" if th else en[0]


def cause_link_summary(data_dict, entry):
    bits = []
    if entry.get("Causes"):
        bits.append("causes " + ", ".join(short_name(data_dict, p["Target"]) for p in entry["Causes"]))
    if entry.get("CausedBy"):
        bits.append("caused by " + ", ".join(short_name(data_dict, p["Target"]) for p in entry["CausedBy"]))
    return ("[Cause link: " + "; ".join(bits) + "]") if bits else "[No cause link]"


def senses_linked_to(data_dict, x_offsets, y_offsets):
    """Senses of X that have a direct cause link with any sense of Y (either direction, or a shared effect)."""
    ys = set(y_offsets)
    linked = []
    for xo in x_offsets:
        e = data_dict.get(xo, {})
        x_effects = {p["Target"] for p in e.get("Causes", [])}
        x_causers = {p["Target"] for p in e.get("CausedBy", [])}
        shared = any(x_effects & {p["Target"] for p in data_dict.get(yo, {}).get("Causes", [])} for yo in ys)
        if (x_effects & ys) or (x_causers & ys) or shared:
            linked.append(xo)
    return linked


def order_senses(data_dict, entries):
    """Senses with a cause link first (stable: WordNet order kept inside each group)."""
    return sorted(entries, key=lambda e: 0 if (e.get("Causes") or e.get("CausedBy")) else 1)


# Word -> offsets lookup tables, built once per loaded JSON.
# Replaces a full scan of every synset (and a very slow difflib scan for typos) on every query.
def get_word_index(data_dict):
    if _INDEX_CACHE["id"] == id(data_dict) and _INDEX_CACHE["index"] is not None:
        return _INDEX_CACHE["index"]

    order = {}
    eng = {}    # lower-case English word (as stored, with underscores) -> [offsets]
    thai = {}   # Thai word exactly as stored -> [offsets]
    for pos, (off, entry) in enumerate(data_dict.items()):
        order[off] = pos
        for w in entry.get("Words", []):
            eng.setdefault(w.lower(), []).append(off)
        for tw in entry.get("ThaiWords", []):
            thai.setdefault(tw, []).append(off)

    # Thai place / class prefixes, so "ปารีส" finds "กรุงปารีส" and "ยุโรป" finds "ทวีปยุโรป"
    thai_short = {}
    for tw in thai:
        short = strip_thai_prefix(tw)
        if short != tw and len(short) >= 2:
            thai_short.setdefault(short, []).append(tw)

    index = {
        "order": order,
        "thai_short": thai_short,
        "eng": eng,
        "thai": thai,
        # Fuzzy vocabularies: display form -> stored keys (same text the old code compared against)
        "eng_fuzzy": sorted({k.replace("_", " ") for k in eng}),
        "thai_fuzzy": sorted({k.replace("_", " ") for k in thai}),
    }
    _INDEX_CACHE["id"] = id(data_dict)
    _INDEX_CACHE["index"] = index
    return index


# Retrieves a list of ALL matching synsets (with fuzzy typo fallback).
# Same rules as before (offset, English words with space/underscore, Thai words), but through
# the cached word index instead of scanning all synsets each time.
def english_verb_lemmas(word):
    w = word.strip().lower()
    if w.startswith("to "):
        w = w[3:].strip()
    if not w or not w.isascii():
        return []
    head, _, rest = w.partition(" ")          # inflect only the first word: "killed off" -> "kill off"
    rest = (" " + rest) if rest else ""
    cands = [head]
    if head.endswith("ies") and len(head) > 4:
        cands.append(head[:-3] + "y")
    if head.endswith("ied") and len(head) > 4:
        cands.append(head[:-3] + "y")
    if head.endswith("es") and len(head) > 3:
        cands.append(head[:-2])
    if head.endswith("s") and not head.endswith("ss") and len(head) > 2:
        cands.append(head[:-1])
    for suf in ("ing", "ed"):
        if head.endswith(suf) and len(head) > len(suf) + 1:
            stem = head[:-len(suf)]
            cands += [stem, stem + "e"]
            if len(stem) > 2 and stem[-1] == stem[-2]:
                cands.append(stem[:-1])        # stopped -> stop
    out = []
    for c in cands:
        c = c + rest
        if c != word.strip().lower() and c not in out:
            out.append(c)
    return out


def find_target_synsets_with_fuzzy(data_dict, query, min_similarity=0.78):
    query_clean = " ".join(query.strip().split())
    query_underscore = query_clean.replace(" ", "_")
    query_lower = query_clean.lower()
    query_underscore_lower = query_underscore.lower()

    idx = get_word_index(data_dict)

    def collect(eng_keys, thai_keys, offset=None):
        found = set()
        if offset and offset in data_dict:
            found.add(offset)
        for k in eng_keys:
            found.update(idx["eng"].get(k, []))
        for k in thai_keys:
            found.update(idx["thai"].get(k, []))
        return [data_dict[o] for o in sorted(found, key=lambda o: idx["order"][o])]

    matches = collect([query_lower, query_underscore_lower], [query_clean, query_underscore], offset=query_clean)
    if matches:
        return matches, query_clean

    # Thai name without its prefix: "ปารีส" -> "กรุงปารีส", "กรุงปารีส"/"นครปารีส" -> same core name
    short_query = strip_thai_prefix(query_clean)
    full_words = idx["thai_short"].get(short_query, [])
    if not full_words and short_query != query_clean:
        full_words = [short_query] if short_query in idx["thai"] else []
    if full_words:
        matches = collect([], full_words)
        if matches:
            return matches, full_words[0].replace("_", " ")

    # English verb forms: "to kill", "kills", "killed", "killing" -> "kill"
    for lemma in english_verb_lemmas(query_lower):
        matches = collect([lemma, lemma.replace(" ", "_")], [])
        if matches:
            return matches, lemma

    # Fuzzy fallback when the user makes a minor spelling mistake
    if len(query_clean) < 2:
        return [], query_clean

    best_ratio = 0.0
    best_matched_word = None

    # get_close_matches prunes with quick upper bounds, so this is far faster than
    # running SequenceMatcher against every word
    for vocab, probe, is_eng in ((idx["thai_fuzzy"], query_clean, False), (idx["eng_fuzzy"], query_lower, True)):
        close = difflib.get_close_matches(probe, vocab, n=1, cutoff=min_similarity)
        if close:
            ratio = difflib.SequenceMatcher(None, probe, close[0]).ratio()
            if ratio > best_ratio:
                best_ratio = ratio
                best_matched_word = close[0]

    if best_ratio >= min_similarity and best_matched_word:
        best_lower = best_matched_word.lower()
        best_underscore = best_matched_word.replace(" ", "_")
        best_underscore_lower = best_underscore.lower()
        matches = collect([best_lower, best_underscore_lower], [best_matched_word, best_underscore])
        return matches, best_matched_word

    return [], query_clean


def find_target_synsets(data_dict, query):
    matches, _ = find_target_synsets_with_fuzzy(data_dict, query)
    return matches


# ==========================================
# EVIDENCE-BASED ANALYSIS HELPERS
# ==========================================
def format_synset_brief(data_dict, offset):
    entry = data_dict.get(offset)
    if not entry:
        return f"{offset} (unknown)"
    eng = entry.get("Words", ["unknown"])[0]
    thai_words = entry.get("ThaiWords", [])
    if thai_words:
        return f"[{offset}] {', '.join(thai_words)} ({eng})"
    return f"[{offset}] {eng}"


def get_primary_ancestor_chain(data_dict, start_offset, max_hops=25):
    chain = [start_offset]
    visited = {start_offset}
    curr = start_offset
    for _ in range(max_hops):
        entry = data_dict.get(curr)
        if not entry:
            break
        hypers = entry.get("Causes", [])
        if not hypers:
            break
        nxt = hypers[0]["Target"]
        if nxt in visited or nxt not in data_dict:
            break
        visited.add(nxt)
        chain.append(nxt)
        curr = nxt
    return chain


def build_evidence_steps(
    data_dict,
    raw_x,
    target_offset,
    raw_y,
    goal_offsets,
    status_code,
    auto_path,
    is_auto_mode=True,
    focused_offset=None
):
    steps = []

    # Step 1: Verify Node X
    if not target_offset or target_offset not in data_dict:
        steps.append(f"Step 1 [Node X]: NOT FOUND — No node matching '{raw_x}' exists in the WordNet dataset.")
    else:
        steps.append(f"Step 1 [Node X]: FOUND — '{raw_x}' resolves to {format_synset_brief(data_dict, target_offset)}.")

    # Step 2: Verify Node Y
    if not raw_y:
        steps.append("Step 2 [Node Y]: NOT PROVIDED — No effect (Y) was specified.")
        return steps
    elif not goal_offsets:
        steps.append(f"Step 2 [Node Y]: NOT FOUND — No node matching '{raw_y}' exists in the WordNet dataset.")
        steps.append(f"Step 3 [Conclusion]: Cannot establish '{raw_x}' causes '{raw_y}' because target node Y ('{raw_y}') does not exist.")
        return steps
    else:
        y_descriptions = "; ".join(format_synset_brief(data_dict, g) for g in goal_offsets)
        steps.append(f"Step 2 [Node Y]: FOUND — '{raw_y}' resolves to {y_descriptions}.")

    # Stop here if X was missing (after verifying Y so both checks are reported)
    if not target_offset or target_offset not in data_dict:
        steps.append(f"Step 3 [Conclusion]: Cannot establish '{raw_x}' causes '{raw_y}' because starting node X ('{raw_x}') does not exist.")
        return steps

    # Step 3+: Cause evidence
    x_brief = format_synset_brief(data_dict, target_offset)
    y_brief = format_synset_brief(data_dict, goal_offsets[0])
    # Y often has several senses (ตาย has 3): name the one actually on the path
    if auto_path and auto_path[-1] in goal_offsets:
        y_brief = format_synset_brief(data_dict, auto_path[-1])

    if is_auto_mode:
        if status_code == "PROVED":
            chain_str = " ⟶ ".join(format_synset_brief(data_dict, n) for n in auto_path)
            steps.append(f"Step 3 [Cause Link]: VERIFIED — WordNet links them directly (X causes Y): {chain_str}.")
        elif status_code == "FALSE_SUBSET":
            rev_chain = " ⟶ ".join(format_synset_brief(data_dict, n) for n in reversed(auto_path))
            steps.append(f"Step 3 [Cause Direction]: INVALID — {x_brief} does NOT cause {y_brief}.")
            steps.append(f"Step 4 [Reverse Evidence]: It is the other way round, {y_brief} causes {x_brief}: {rev_chain}.")
        elif status_code == "FALSE_BRANCH":
            # Split auto_path into upward steps (X -> LCA) and downward steps (LCA -> Y)
            u_steps = 0
            while u_steps + 1 < len(auto_path):
                curr_parents = {h["Target"] for h in data_dict.get(auto_path[u_steps], {}).get("Causes", [])}
                if auto_path[u_steps + 1] in curr_parents:
                    u_steps += 1
                else:
                    break
            lca_offset = auto_path[u_steps]
            lca_brief = format_synset_brief(data_dict, lca_offset)
            x_to_lca = " → ".join(format_synset_brief(data_dict, n) for n in auto_path[:u_steps + 1])
            y_to_lca = " → ".join(format_synset_brief(data_dict, n) for n in reversed(auto_path[u_steps:]))

            steps.append(f"Step 3 [Shared Effect]: INVALID — {x_brief} does NOT cause {y_brief}; they are two different causes.")
            steps.append(f"Step 4 [Common Effect Evidence]: Both cause the same thing, {lca_brief} (X: {x_to_lca} | Y: {y_to_lca}).")
        else:
            x_effects = [p["Target"] for p in data_dict.get(target_offset, {}).get("Causes", [])]
            y_causers = sorted({p["Target"] for g in goal_offsets for p in data_dict.get(g, {}).get("CausedBy", [])})
            x_eff_str = ", ".join(format_synset_brief(data_dict, n) for n in x_effects) or "nothing (no cause link in WordNet)"
            y_cau_str = ", ".join(format_synset_brief(data_dict, n) for n in y_causers) or "nothing (no cause link in WordNet)"
            steps.append(f"Step 3 [Cause Search]: INVALID — WordNet has no direct cause link from {x_brief} to {y_brief}. {x_brief} causes: {x_eff_str}.")
            steps.append(f"Step 4 [What Causes Y]: {y_brief} is caused by: {y_cau_str}.")
    else:
        # Manual mode evidence
        up_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="up")
        if focused_offset and focused_offset in goal_offsets and up_path:
            chain_str = " ⟶ ".join(format_synset_brief(data_dict, n) for n in up_path)
            steps.append(f"Step 3 [Manual Proof]: VERIFIED — Reached target {y_brief}: {chain_str}.")
        elif up_path:
            steps.append(f"Step 3 [Manual Exploration]: In progress — {x_brief} directly causes {format_synset_brief(data_dict, up_path[-1])}. Press ▼ to go to its effect.")
        else:
            down_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="down")
            if down_path:
                y_on_path = format_synset_brief(data_dict, down_path[-1])
                steps.append(f"Step 3 [Cause Evidence]: INVALID — {x_brief} does not cause {y_on_path}; {y_on_path} actually causes {x_brief}.")
            else:
                x_effects = [p["Target"] for p in data_dict.get(target_offset, {}).get("Causes", [])]
                x_eff_str = ", ".join(format_synset_brief(data_dict, n) for n in x_effects) or "nothing in WordNet"
                steps.append(f"Step 3 [Cause Evidence]: INVALID — {y_brief} is not among the effects of {x_brief} ({x_eff_str}).")

    return steps


def print_evidence_block(steps):
    print("EVIDENCE_START")
    for s in steps:
        print(s.replace("|", "/"))
    print("EVIDENCE_END")


# Builds a multi-line string containing all Thai words, English word, and Source
def get_node_label(data_dict, offset):
    if str(offset).startswith("OTHERS_"):
        count = offset.split("_")[-1]
        return f"Others (+{count} more)"

    entry = data_dict.get(offset)
    if entry:
        english_word = entry.get("Words", ["unknown"])[0]
        thai_words = entry.get("ThaiWords", [])
        source = entry.get("ThaiWordsSource", "")

        if thai_words:
            # Verbs often have many Thai words (die has 22): show the first few, count the rest
            thai_display = ", ".join(thai_words[:4])
            if len(thai_words) > 4:
                thai_display += f" (+{len(thai_words) - 4})"
            label = f"{offset}: {thai_display}\\n({english_word})"
            if source:
                label += f"\\n{source}"
            return label
        else:
            return f"{offset}: {english_word}"

    return f"{offset}: unknown"


def format_synset_link(data_dict, target_offset):
    target_entry = data_dict.get(target_offset)
    if target_entry:
        thai_list = target_entry.get("ThaiWords", [])
        if thai_list:
            word_part = thai_list[0].replace(" ", "_")
        else:
            eng_list = target_entry.get("Words", ["unknown"])
            word_part = eng_list[0].replace(" ", "_")
    else:
        word_part = "unknown"

    return f"{target_offset}-{word_part}"


def get_synset_payload(data_dict, offset):
    entry = data_dict.get(offset)
    if entry:
        words_list = entry.get("Words", ["unknown"])
        first_eng = words_list[0]
        all_eng = ", ".join(words_list)

        thai_words = entry.get("ThaiWords", [])
        thai_display = ", ".join(thai_words) if thai_words else "-"

        if thai_words:
            btn_text = f"{offset}: {thai_display} ({first_eng})"
        else:
            btn_text = f"{offset}: ({first_eng})"

        source = entry.get("ThaiWordsSource", "-") or "-"
        gloss = entry.get("Gloss", "No gloss available").replace("\n", " ").replace("|", "/")

        hyper_ids = [h["Target"] for h in entry.get("Causes", [])]
        hypo_ids = [h["Target"] for h in entry.get("CausedBy", [])]

        hyper_links = [format_synset_link(data_dict, h_id) for h_id in hyper_ids]
        hypo_links = [format_synset_link(data_dict, h_id) for h_id in hypo_ids]

        hyper_str = ", ".join(hyper_links) if hyper_links else "None"
        hypo_str = f"{len(hypo_links)} synset(s)" + (f" ({', '.join(hypo_links)})" if hypo_links else "")

        return f"{offset}|{btn_text}|{all_eng}|{thai_display}|{source}|{gloss}|{hyper_str}|{hypo_str}"
    return f"{offset}|{offset}: unknown|unknown|-|-|No details available|None|0"


def format_dropdown_option(data_dict, offset):
    entry = data_dict.get(offset)
    if entry:
        thai_words = entry.get("ThaiWords", [])
        thai_str = ", ".join(thai_words) if thai_words else "-"
        eng_words = entry.get("Words", ["unknown"])
        eng_str = eng_words[0] if eng_words else "unknown"
    else:
        thai_str = "-"
        eng_str = "unknown"
    return f"Synset: {offset}, TH: {thai_str}, ENG: {eng_str}"


def format_parent_menu_option(data_dict, offset):
    entry = data_dict.get(offset)
    if entry:
        thai_words = entry.get("ThaiWords", [])
        eng_words = entry.get("Words", ["unknown"])
        eng_str = eng_words[0] if eng_words else "unknown"
        if thai_words:
            thai_str = ", ".join(thai_words)
            return f"{offset}: {thai_str}, {eng_str}"
        return f"{offset}: {eng_str}"
    return f"{offset}: unknown"


def format_depth_dropdown_option(data_dict, offset, parent_offsets):
    base_text = format_dropdown_option(data_dict, offset)
    parent_names = []
    for p_off in sorted(list(parent_offsets)):
        p_entry = data_dict.get(p_off)
        if p_entry:
            p_words = p_entry.get("Words", [p_off])
            parent_names.append(p_words[0] if p_words else p_off)
        else:
            parent_names.append(p_off)

    if parent_names:
        return f"{base_text}  [Causes: {', '.join(parent_names)}]"
    return base_text


# ==========================================
# LEGACY FILTER (tpFilter) TRAVERSAL HELPERS
# ==========================================
def traverse_downward(data_dict, current_offset, edges, current_depth, max_depth, level_limits, visited_down):
    if current_depth > max_depth or (current_offset, current_depth) in visited_down:
        return
    visited_down.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    hyponyms = entry.get("CausedBy", [])
    limit = level_limits.get(current_depth, None)

    if limit is not None and len(hyponyms) > limit:
        shown_hyps = hyponyms[:limit]
        remaining = len(hyponyms) - limit
        if remaining > 0:
            edges.add((current_offset, f"OTHERS_{current_offset}_{remaining}"))
    else:
        shown_hyps = hyponyms

    for hyp in shown_hyps:
        child_offset = hyp["Target"]
        edges.add((current_offset, child_offset))
        traverse_downward(data_dict, child_offset, edges, current_depth + 1, max_depth, level_limits, visited_down)


def traverse_upward(data_dict, current_offset, edges, current_depth, max_depth, lateral_limits, visited_up):
    if current_depth > max_depth or (current_offset, current_depth) in visited_up:
        return
    visited_up.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    for parent_hyp in entry.get("Causes", []):
        parent_offset = parent_hyp["Target"]
        edges.add((parent_offset, current_offset))

        parent_entry = data_dict.get(parent_offset)
        if parent_entry:
            if current_depth in lateral_limits:
                sib_limit, child_limit = lateral_limits[current_depth]
                all_sibs = parent_entry.get("CausedBy", [])
                actual_sibs = [h for h in all_sibs if h["Target"] != current_offset]

                if sib_limit is not None and len(actual_sibs) > sib_limit:
                    shown_sibs = actual_sibs[:sib_limit]
                    rem_sibs = len(actual_sibs) - sib_limit
                    if rem_sibs > 0:
                        edges.add((parent_offset, f"OTHERS_{parent_offset}_{rem_sibs}"))
                else:
                    shown_sibs = actual_sibs

                for sib_hyp in shown_sibs:
                    sib_offset = sib_hyp["Target"]
                    edges.add((parent_offset, sib_offset))

                    sib_entry = data_dict.get(sib_offset)
                    if sib_entry:
                        sib_children = sib_entry.get("CausedBy", [])
                        if child_limit is not None and len(sib_children) > child_limit:
                            shown_children = sib_children[:child_limit]
                            rem_children = len(sib_children) - child_limit
                            if rem_children > 0:
                                edges.add((sib_offset, f"OTHERS_{sib_offset}_{rem_children}"))
                        else:
                            shown_children = sib_children

                        for ch_hyp in shown_children:
                            edges.add((sib_offset, ch_hyp["Target"]))

            traverse_upward(data_dict, parent_offset, edges, current_depth + 1, max_depth, lateral_limits, visited_up)


def build_family_tree_edges(
    data_dict, target_offset, edges,
    max_children=None, max_grandchildren=None, max_great_grandchildren=None,
    max_siblings=None, max_nephews=None, max_uncles=None, max_cousins=None,
    max_great_uncles=None, max_first_cousins_once_removed=None,
    hierarchy_level=None
):
    target_entry = data_dict.get(target_offset)
    if not target_entry:
        return

    if hierarchy_level is not None and hierarchy_level >= 0:
        max_up_levels = hierarchy_level
        max_down_levels = hierarchy_level
    else:
        max_up_levels = 0
        max_down_levels = 0

    down_limits = {
        1: max_children,
        2: max_grandchildren,
        3: max_great_grandchildren
    }

    lateral_limits = {
        1: (max_siblings, max_nephews),
        2: (max_uncles, max_cousins),
        3: (max_great_uncles, max_first_cousins_once_removed)
    }

    visited_down = set()
    traverse_downward(data_dict, target_offset, edges, 1, max_down_levels, down_limits, visited_down)

    visited_up = set()
    traverse_upward(data_dict, target_offset, edges, 1, max_up_levels, lateral_limits, visited_up)


# ==========================================
# NEW FILTER (tpNewFilter) TRAVERSAL HELPERS
# ==========================================
def traverse_lateral_downward(
    data_dict, current_offset, edges, current_depth, max_depth,
    depth_selected, anc_level, visited, dropdown_options
):
    if (anc_level, current_offset, current_depth) in visited:
        return
    visited.add((anc_level, current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    hyponyms = entry.get("CausedBy", [])

    if current_depth > max_depth:
        if len(hyponyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(hyponyms)}"))
        return

    depth_bucket = dropdown_options["anc_depth"].setdefault((anc_level, current_depth), {})
    for hyp in hyponyms:
        depth_bucket.setdefault(hyp["Target"], set()).add(current_offset)

    # Only the nodes ticked in the "Depth N" picker are drawn. Nothing ticked = nothing drawn:
    # the hidden nodes are summarised as "Others (+N more)" (this used to mean "show all").
    selected_at_depth = set(depth_selected.get(str(current_depth), [])) if depth_selected else set()
    shown_hyps = [h for h in hyponyms if h["Target"] in selected_at_depth]
    remaining = len(hyponyms) - len(shown_hyps)
    if remaining > 0:
        edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))

    for child_hyp in shown_hyps:
        child_offset = child_hyp["Target"]
        edges.add((current_offset, child_offset))
        traverse_lateral_downward(
            data_dict, child_offset, edges, current_depth + 1, max_depth,
            depth_selected, anc_level, visited, dropdown_options
        )


def traverse_downward_new(data_dict, current_offset, edges, current_depth, max_depth, desc_cfg, visited_down, dropdown_options):
    if (current_offset, current_depth) in visited_down:
        return
    visited_down.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    hyponyms = entry.get("CausedBy", [])

    if current_depth > max_depth:
        if len(hyponyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(hyponyms)}"))
        return

    desc_bucket = dropdown_options["descendants"].setdefault(current_depth, {})
    for hyp in hyponyms:
        desc_bucket.setdefault(hyp["Target"], set()).add(current_offset)

    cfg = desc_cfg.get(str(current_depth), {})
    show_desc = cfg.get("show_descendants", True)
    use_custom = cfg.get("use_custom_selection", False)
    selected_desc = set(cfg.get("selected_descendants", []))

    if not show_desc:
        shown_hyps = []
    elif use_custom:
        shown_hyps = [h for h in hyponyms if h["Target"] in selected_desc]
    else:
        shown_hyps = hyponyms

    remaining = len(hyponyms) - len(shown_hyps)
    if remaining > 0:
        edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))

    for hyp in shown_hyps:
        child_offset = hyp["Target"]
        edges.add((current_offset, child_offset))
        traverse_downward_new(data_dict, child_offset, edges, current_depth + 1, max_depth, desc_cfg, visited_down, dropdown_options)


def traverse_upward_new(data_dict, current_offset, edges, current_depth, max_depth, anc_cfg, visited_up, visited_lat, dropdown_options):
    if (current_offset, current_depth) in visited_up:
        return
    visited_up.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    hypernyms = entry.get("Causes", [])

    if current_depth > max_depth:
        if len(hypernyms) > 0:
            edges.add((f"OTHERS_ANC_OF_{current_offset}_{len(hypernyms)}", current_offset))
        return

    cfg = anc_cfg.get(str(current_depth), {})
    show_other = cfg.get("show_other_children", True)
    selected_other = set(cfg.get("selected_other_children", []))
    lateral_depth = cfg.get("depth", 0) or 0
    depth_selected = cfg.get("depth_selected", {})

    for parent_hyp in hypernyms:
        parent_offset = parent_hyp["Target"]
        edges.add((parent_offset, current_offset))

        parent_entry = data_dict.get(parent_offset)
        if parent_entry:
            all_sibs = parent_entry.get("CausedBy", [])
            actual_sibs = [h for h in all_sibs if h["Target"] != current_offset]

            anc_bucket = dropdown_options["ancestors"].setdefault(current_depth, {})
            for sib_hyp in actual_sibs:
                anc_bucket.setdefault(sib_hyp["Target"], set()).add(parent_offset)

            if show_other and selected_other:
                displayed_sibs = [h for h in actual_sibs if h["Target"] in selected_other]
            else:
                displayed_sibs = []

            rem_sibs = len(actual_sibs) - len(displayed_sibs)
            if rem_sibs > 0:
                edges.add((parent_offset, f"OTHERS_{parent_offset}_{rem_sibs}"))

            for sib_hyp in displayed_sibs:
                sib_offset = sib_hyp["Target"]
                edges.add((parent_offset, sib_offset))

                traverse_lateral_downward(
                    data_dict, sib_offset, edges, 1, lateral_depth,
                    depth_selected, current_depth, visited_lat, dropdown_options
                )

            traverse_upward_new(data_dict, parent_offset, edges, current_depth + 1, max_depth, anc_cfg, visited_up, visited_lat, dropdown_options)


# ==========================================
# BASIC FILTER (Expand: N) TRAVERSAL HELPERS
# ==========================================
def traverse_downward_expand(data_dict, current_offset, edges, current_depth, expand_level, visited_down, dropdown_options, expand_snapshot):
    if (current_offset, current_depth) in visited_down:
        return
    visited_down.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    hyponyms = entry.get("CausedBy", [])

    if current_depth > expand_level:
        if len(hyponyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(hyponyms)}"))
        return

    desc_bucket = dropdown_options["descendants"].setdefault(current_depth, {})
    for hyp in hyponyms:
        desc_bucket.setdefault(hyp["Target"], set()).add(current_offset)

    shown_hyps = hyponyms[:expand_level]
    remaining = len(hyponyms) - len(shown_hyps)
    if remaining > 0:
        edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))

    for hyp in shown_hyps:
        child_offset = hyp["Target"]
        expand_snapshot["descendants"].setdefault(current_depth, set()).add(child_offset)
        edges.add((current_offset, child_offset))
        traverse_downward_expand(
            data_dict, child_offset, edges, current_depth + 1, expand_level, visited_down, dropdown_options, expand_snapshot
        )


def traverse_upward_expand(data_dict, current_offset, edges, current_depth, expand_level, visited_up, dropdown_options, expand_snapshot):
    if (current_offset, current_depth) in visited_up:
        return
    visited_up.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    hypernyms = entry.get("Causes", [])

    if current_depth > expand_level:
        if len(hypernyms) > 0:
            edges.add((f"OTHERS_ANC_OF_{current_offset}_{len(hypernyms)}", current_offset))
        return

    for parent_hyp in hypernyms:
        parent_offset = parent_hyp["Target"]
        edges.add((parent_offset, current_offset))

        parent_entry = data_dict.get(parent_offset)
        if parent_entry:
            all_sibs = parent_entry.get("CausedBy", [])
            actual_sibs = [h for h in all_sibs if h["Target"] != current_offset]

            anc_bucket = dropdown_options["ancestors"].setdefault(current_depth, {})
            for sib_hyp in actual_sibs:
                anc_bucket.setdefault(sib_hyp["Target"], set()).add(parent_offset)

            displayed_sibs = actual_sibs[:expand_level]
            rem_sibs = len(actual_sibs) - len(displayed_sibs)
            if rem_sibs > 0:
                edges.add((parent_offset, f"OTHERS_{parent_offset}_{rem_sibs}"))

            for sib_hyp in displayed_sibs:
                sib_offset = sib_hyp["Target"]
                expand_snapshot["ancestors"].setdefault(current_depth, set()).add(sib_offset)
                edges.add((parent_offset, sib_offset))

                sib_entry = data_dict.get(sib_offset)
                if sib_entry:
                    sib_hyps = sib_entry.get("CausedBy", [])
                    if len(sib_hyps) > 0:
                        edges.add((sib_offset, f"OTHERS_DES_OF_{sib_offset}_{len(sib_hyps)}"))

            traverse_upward_expand(
                data_dict, parent_offset, edges, current_depth + 1, expand_level, visited_up, dropdown_options, expand_snapshot
            )


def build_family_tree_edges_new_filter(data_dict, target_offset, edges, config, dropdown_options, expand_snapshot):
    if not data_dict.get(target_offset):
        return

    if config.get("mode") == "expand":
        expand_level = config.get("expand", 0)
        if expand_level is None or expand_level < 0:
            expand_level = 0

        expand_snapshot["active"] = True
        expand_snapshot["expand_level"] = expand_level

        traverse_downward_expand(data_dict, target_offset, edges, 1, expand_level, set(), dropdown_options, expand_snapshot)
        traverse_upward_expand(data_dict, target_offset, edges, 1, expand_level, set(), dropdown_options, expand_snapshot)
        return

    fallback_hierarchy = config.get("hierarchy", 0)
    ancestor_layers = config.get("ancestor_layers", fallback_hierarchy)
    descendant_layers = config.get("descendant_layers", fallback_hierarchy)

    if ancestor_layers is None or ancestor_layers < 0:
        ancestor_layers = 0
    if descendant_layers is None or descendant_layers < 0:
        descendant_layers = 0

    anc_cfg = config.get("ancestors", {})
    desc_cfg = config.get("descendants", {})

    traverse_downward_new(data_dict, target_offset, edges, 1, descendant_layers, desc_cfg, set(), dropdown_options)
    traverse_upward_new(data_dict, target_offset, edges, 1, ancestor_layers, anc_cfg, set(), set(), dropdown_options)


# ==========================================
# AUTO-TO-ADVANCE-FILTER SNAPSHOT HELPER
# ==========================================
def build_auto_advance_snapshot(data_dict, target_offset, auto_status, auto_path, expand_level, expand_snapshot, dropdown_options):
    anc_layers = expand_level
    desc_layers = expand_level
    anc_selected = {}
    anc_depths = {}
    anc_depth_selected = {}   # {level: {depth: {offset}}} path nodes below the "other child", so Depth shows them
    desc_selected = {}

    for lvl, offs in expand_snapshot.get("ancestors", {}).items():
        anc_selected.setdefault(lvl, set()).update(offs)

    for lvl, offs in expand_snapshot.get("descendants", {}).items():
        desc_selected.setdefault(lvl, set()).update(offs)

    if auto_status == "PROVED" and len(auto_path) > 1:
        anc_layers = max(anc_layers, len(auto_path) - 1)
    elif auto_status == "FALSE_SUBSET" and len(auto_path) > 1:
        desc_layers = max(desc_layers, len(auto_path) - 1)
        for depth_idx in range(1, len(auto_path)):
            desc_selected.setdefault(depth_idx, set()).add(auto_path[depth_idx])
    elif auto_status == "FALSE_BRANCH" and len(auto_path) > 1:
        u_steps = 0
        while u_steps + 1 < len(auto_path):
            curr_parents = {h["Target"] for h in data_dict.get(auto_path[u_steps], {}).get("Causes", [])}
            if auto_path[u_steps + 1] in curr_parents:
                u_steps += 1
            else:
                break

        d_steps = (len(auto_path) - 1) - u_steps
        if u_steps > 0:
            anc_layers = max(anc_layers, u_steps)
            if u_steps + 1 < len(auto_path):
                anc_selected.setdefault(u_steps, set()).add(auto_path[u_steps + 1])
            if d_steps > 1:
                anc_depths[u_steps] = d_steps - 1
                # Tick the path nodes at each depth: a Depth level with nothing ticked now shows "Others" only
                for depth_idx in range(1, d_steps):
                    path_idx = u_steps + 1 + depth_idx
                    if path_idx < len(auto_path):
                        anc_depth_selected.setdefault(u_steps, {}).setdefault(depth_idx, set()).add(auto_path[path_idx])

    # Populate dropdown_options for the snapped Advance Filter layers so pickers are ready immediately
    sim_anc_cfg = {}
    for lvl in range(1, anc_layers + 1):
        sim_anc_cfg[str(lvl)] = {
            "show_other_children": True,
            "selected_other_children": list(anc_selected.get(lvl, set())),
            "depth": anc_depths.get(lvl, 0),
            "depth_selected": {str(d): list(offs) for d, offs in anc_depth_selected.get(lvl, {}).items()}
        }

    sim_desc_cfg = {}
    for lvl in range(1, desc_layers + 1):
        has_sel = lvl in desc_selected and len(desc_selected[lvl]) > 0
        sim_desc_cfg[str(lvl)] = {
            "show_descendants": True,
            "use_custom_selection": has_sel,
            "selected_descendants": list(desc_selected.get(lvl, set()))
        }

    dummy_edges = set()
    if desc_layers > 0:
        traverse_downward_new(data_dict, target_offset, dummy_edges, 1, desc_layers, sim_desc_cfg, set(), dropdown_options)
    if anc_layers > 0:
        traverse_upward_new(data_dict, target_offset, dummy_edges, 1, anc_layers, sim_anc_cfg, set(), set(), dropdown_options)

    return {
        "anc_layers": anc_layers,
        "desc_layers": desc_layers,
        "anc_selected": anc_selected,
        "anc_depths": anc_depths,
        "anc_depth_selected": anc_depth_selected,
        "desc_selected": desc_selected
    }


# ==========================================
# DAG POST-PROCESSING (EDGE & "OTHERS" SYNC)
# ==========================================
def reconcile_edges_and_others(data_dict, target_offset, edges, connect_visible_nodes=True):
    real_edges = set()
    other_anc_nodes = set()
    other_des_nodes = set()

    for u, v in edges:
        if str(u).startswith("OTHERS_ANC_OF_"):
            other_anc_nodes.add(v)
        elif str(v).startswith("OTHERS_"):
            other_des_nodes.add(u)
        else:
            real_edges.add((u, v))

    real_nodes = {target_offset}
    for u, v in real_edges:
        real_nodes.add(u)
        real_nodes.add(v)

    if connect_visible_nodes:
        for node_id in real_nodes:
            entry = data_dict.get(node_id)
            if not entry:
                continue
            for parent_hyp in entry.get("Causes", []):
                parent_id = parent_hyp["Target"]
                if parent_id in real_nodes:
                    real_edges.add((parent_id, node_id))

    displayed_parents = {}
    displayed_children = {}
    for u, v in real_edges:
        displayed_children.setdefault(u, set()).add(v)
        displayed_parents.setdefault(v, set()).add(u)

    final_edges = set(real_edges)

    for node_id in other_anc_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_parents = {h["Target"] for h in entry.get("Causes", [])}
        hidden_parents = len(all_parents - displayed_parents.get(node_id, set()))
        if hidden_parents > 0:
            final_edges.add((f"OTHERS_ANC_OF_{node_id}_{hidden_parents}", node_id))

    for node_id in other_des_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_children = {h["Target"] for h in entry.get("CausedBy", [])}
        hidden_children = len(all_children - displayed_children.get(node_id, set()))
        if hidden_children > 0:
            final_edges.add((node_id, f"OTHERS_DES_OF_{node_id}_{hidden_children}"))

    return final_edges


# ==========================================
# PROOF PATH HIGHLIGHTING HELPER
# ==========================================
def get_proof_path_edges(edges, ancestor_offset, descendant_offset):
    if ancestor_offset == descendant_offset:
        return set()

    forward_adj = {}
    reverse_adj = {}
    for u, v in edges:
        if str(u).startswith("OTHERS_") or str(v).startswith("OTHERS_"):
            continue
        forward_adj.setdefault(u, set()).add(v)
        reverse_adj.setdefault(v, set()).add(u)

    reachable_from_anc = set()
    stack = [ancestor_offset]
    while stack:
        curr = stack.pop()
        if curr in reachable_from_anc:
            continue
        reachable_from_anc.add(curr)
        stack.extend(forward_adj.get(curr, ()))

    if descendant_offset not in reachable_from_anc:
        return set()

    can_reach_desc = set()
    stack = [descendant_offset]
    while stack:
        curr = stack.pop()
        if curr in can_reach_desc:
            continue
        can_reach_desc.add(curr)
        stack.extend(reverse_adj.get(curr, ()))

    path_nodes = reachable_from_anc & can_reach_desc
    return {(u, v) for (u, v) in edges if u in path_nodes and v in path_nodes}


# ==========================================
# AUTO MODE: SHORTEST PATH (BFS) HELPER
# ==========================================
# Direct cause only (user's rule): X causes Y only when WordNet links them in one step.
# (WordNet 3.0 has no cause chains longer than one step anyway.)
MAX_CAUSE_HOPS = 1


def find_shortest_path_bfs(data_dict, start_offset, goal_offsets, direction="up", max_hops=MAX_CAUSE_HOPS):
    goal_set = set(goal_offsets)
    if start_offset in goal_set:
        return [start_offset]

    visited = {start_offset}
    queue = deque([[start_offset]])

    while queue:
        path = queue.popleft()
        curr = path[-1]
        entry = data_dict.get(curr)
        if not entry:
            continue
        if max_hops is not None and len(path) - 1 >= max_hops:
            continue

        neighbors = []
        if direction in ("up", "both"):
            neighbors.extend(h["Target"] for h in entry.get("Causes", []))
        if direction in ("down", "both"):
            neighbors.extend(h["Target"] for h in entry.get("CausedBy", []))

        for nxt in neighbors:
            if nxt not in visited and nxt in data_dict:
                new_path = path + [nxt]
                if nxt in goal_set:
                    return new_path
                visited.add(nxt)
                queue.append(new_path)

    return None

def find_lca_branch_path(data_dict, start_offset, goal_offsets):
    # 1. Collect shortest strictly-upward paths from X to all of its ancestors
    anc_paths_from_x = {start_offset: [start_offset]}
    queue = deque([start_offset])

    while queue:
        curr = queue.popleft()
        curr_path = anc_paths_from_x[curr]
        entry = data_dict.get(curr)
        if not entry or len(curr_path) - 1 >= MAX_CAUSE_HOPS:
            continue
        for h in entry.get("Causes", []):
            parent = h["Target"]
            if parent in data_dict and parent not in anc_paths_from_x:
                anc_paths_from_x[parent] = curr_path + [parent]
                queue.append(parent)

    # 2. Collect shortest strictly-upward paths from Y (goal_offsets) to all of its ancestors
    anc_paths_from_y = {}
    queue = deque()
    for g in goal_offsets:
        if g in data_dict and g not in anc_paths_from_y:
            anc_paths_from_y[g] = [g]
            queue.append(g)

    while queue:
        curr = queue.popleft()
        curr_path = anc_paths_from_y[curr]
        entry = data_dict.get(curr)
        if not entry or len(curr_path) - 1 >= MAX_CAUSE_HOPS:
            continue
        for h in entry.get("Causes", []):
            parent = h["Target"]
            if parent in data_dict and parent not in anc_paths_from_y:
                anc_paths_from_y[parent] = curr_path + [parent]
                queue.append(parent)

    # 3. Find common ancestors and pick the one with the shortest total taxonomic path
    common_ancestors = set(anc_paths_from_x.keys()) & set(anc_paths_from_y.keys())
    if not common_ancestors:
        return None

    best_lca = min(
        common_ancestors,
        key=lambda anc: (
            len(anc_paths_from_x[anc]) + len(anc_paths_from_y[anc]),
            len(anc_paths_from_x[anc]),
            anc
        )
    )

    up_part = anc_paths_from_x[best_lca]                         # [X, ..., LCA]
    down_part = list(reversed(anc_paths_from_y[best_lca]))[1:]   # [child_of_LCA, ..., Y]
    return up_part + down_part

# ==========================================
# LIST MODE (X and Y can be lists)
# ==========================================
SEPARATORS = {"หรือ", "และ", "กับ", ",", "/", "&", "and", "or"}
OR_WORDS = {"หรือ", "or"}
SPLIT_RE = r"(หรือ|และ|กับ|,|/|&|\band\b|\bor\b)"


def norm(s):
    return " ".join(s.replace("_", " ").lower().split())


def split_terms(text, vocab):
    """Return (list_of_terms, 'and' | 'or')."""
    s = norm(text)
    if s in vocab:
        return [s], "and"

    def letter(c):
        return c.isascii() and c.isalpha()

    # Dictionary segmentation: cover the whole text with the fewest known words
    n = len(s)
    best = [None] * (n + 1)
    best[n] = (0, [])
    for i in range(n - 1, -1, -1):
        options = []
        if s[i] == " " and best[i + 1]:
            options.append(best[i + 1])
        for j in range(i + 1, n + 1):
            if best[j] is None:
                continue
            # never cut an English word in the middle
            if (i and letter(s[i - 1]) and letter(s[i])) or (j < n and letter(s[j - 1]) and letter(s[j])):
                continue
            piece = s[i:j]
            if piece in SEPARATORS:
                options.append((best[j][0], [piece] + best[j][1]))
            elif piece in vocab:
                options.append((best[j][0] + 1, [piece] + best[j][1]))
        if options:
            best[i] = min(options, key=lambda o: o[0])

    if best[0] and best[0][0] > 0:
        parts = best[0][1]
    else:
        # Typos / unknown words: split on separators only, fuzzy match runs later
        parts = [p.strip() for p in re.split(SPLIT_RE, s) if p.strip()]

    terms = list(dict.fromkeys(p for p in parts if p not in SEPARATORS))
    op = "or" if any(p in OR_WORDS for p in parts) else "and"
    return terms, op


def get_vocab(data_dict):
    # Built once per loaded graph instead of on every query
    if _VOCAB_CACHE["id"] != id(data_dict):
        vocab = set(data_dict)
        for e in data_dict.values():
            vocab.update(norm(w) for w in e.get("Words", []) + e.get("ThaiWords", []))
        _VOCAB_CACHE["vocab"] = vocab
        _VOCAB_CACHE["id"] = id(data_dict)
    return _VOCAB_CACHE["vocab"]


def split_query(data_dict, text):
    return split_terms(text, get_vocab(data_dict)) if text else ([], "and")


def prepare_list(data_dict, query, goal_query):
    """None for a single X and Y. Otherwise all paths and results for the X/Y lists."""
    xs, x_op = split_query(data_dict, query)
    ys, y_op = split_query(data_dict, goal_query)
    if len(xs) <= 1 and len(ys) <= 1:
        return None

    def senses(term):
        return [m["Offset"] for m in find_target_synsets_with_fuzzy(data_dict, term)[0]]

    x_senses = {x: senses(x) for x in xs}
    y_senses = {y: senses(y) for y in ys}
    all_y = [o for y in ys for o in y_senses[y]]
    for x in xs:
        linked = senses_linked_to(data_dict, x_senses[x], all_y)
        if len(linked) == 1:
            x_senses[x] = linked          # only one meaning of X is cause-linked to Y: use it
        else:
            x_senses[x] = [e["Offset"] for e in order_senses(data_dict, [data_dict[o] for o in x_senses[x]])]

    # Ask which meaning is wanted, one ambiguous X word at a time.
    # Only the ambiguous word itself is shown/asked about; the rest of the
    # list (e.g. "lancelet" in "สุนัขและlancelet") is left untouched.
    for x in xs:
        if len(x_senses[x]) > 1:
            print("POLYSEMY_START")
            print(f"POLYSEMY_TERM|{x}")
            for off in x_senses[x]:
                e = data_dict[off]
                gloss = e.get("Gloss", "").replace("\n", " ").replace("|", "/")
                gloss = f"{cause_link_summary(data_dict, e)}  {gloss}"
                print(f"{off}|{', '.join(e.get('Words', []))}|{', '.join(e.get('ThaiWords', []))}|{gloss}")
            print("POLYSEMY_END")
            sys.exit(0)

    roots = [x_senses[x][0] for x in xs if x_senses[x]]
    if not roots:
        print(f"NOT_FOUND_X|{query}")
        sys.exit(0)

    info = {"roots": roots, "goals": list(dict.fromkeys(o for y in ys for o in y_senses[y])),
            "path_edges": set(), "false_edges": set(), "path_nodes": [], "proven": [],
            "evidence": [], "first_path": [roots[0]], "first_status": "GOAL_NOT_FOUND"}

    def add_path(path):
        info["path_nodes"].extend(n for n in path if n not in info["path_nodes"])
        added = set()
        for u, v in zip(path, path[1:]):
            parents = {h["Target"] for h in data_dict[u].get("Causes", [])}
            added.add((v, u) if v in parents else (u, v))
        info["path_edges"].update(added)
        return added

    rows = []
    for i, x in enumerate(xs):
        row = []
        for j, y in enumerate(ys):
            root = x_senses[x][0] if x_senses[x] else None
            goals = y_senses[y]
            status, path = "NOT_CONNECTED", [root] if root else []
            if root and goals:
                up = find_shortest_path_bfs(data_dict, root, goals, "up")
                down = None if up else find_shortest_path_bfs(data_dict, root, goals, "down")
                branch = None if up or down else find_lca_branch_path(data_dict, root, goals)
                if up:
                    status, path = "PROVED", up
                    info["proven"].append((root, up[-1]))
                elif down:
                    status, path = "FALSE_SUBSET", down
                elif branch:
                    status, path = "FALSE_BRANCH", branch
                added = add_path(path)
                if status != "PROVED":
                    info["false_edges"].update(added)
                if i == 0 and j == 0:
                    info["first_path"], info["first_status"] = path, status
            if root and status in ("NOT_CONNECTED",):
                add_path(get_primary_ancestor_chain(data_dict, root))
            row.append(status == "PROVED")
            info["evidence"].append(f"=== {x} → {y}: {'TRUE' if row[-1] else 'FALSE'} ===")
            info["evidence"] += build_evidence_steps(data_dict, x, root, y, goals, status, path)
        rows.append(any(row) if y_op == "or" else all(row))

    result = any(rows) if x_op == "or" else all(rows)

    def label(terms, op):
        names = [data_dict[t].get("ThaiWords", [t])[0] if t in data_dict else t for t in terms]
        return (" หรือ " if op == "or" else " และ ").join(names)

    passed = len({(i, y) for i, y in info["proven"]})
    info["result"] = result
    info["summary"] = f"LIST_RESULT|{int(result)}|{passed}|{len(xs) * len(ys)}|{label(xs, x_op)}|{label(ys, y_op)}"
    return info


def parse_limit(arg):
    try:
        val = int(arg)
        return val if val >= 0 else None
    except ValueError:
        return None


# The "current node" sign: the same dark-blue ring around the focused node, whatever that node is.
# Graphviz gives every border of a node one colour, so the node is drawn with three borders and the
# SVG is adjusted: the inner one is the node's own border (X, Y, proved, ...), the middle one is
# removed to leave a gap, and the outer one becomes the ring.
CURRENT_RING_COLOR = "#0D47A1"


def draw_current_node_ring(svg_path, node_id):
    with open(svg_path, "r", encoding="utf-8", newline="") as f:
        svg = f.read()
    start = svg.find(f"<title>{node_id}</title>")
    if start < 0:
        return
    end = svg.find("</g>", start)
    node = svg[start:end]
    borders = list(re.finditer(r"<(?:polygon|path)\b[^>]*/>\s*", node))
    if len(borders) != 3:
        return
    middle, outer = borders[1], borders[2]
    ring = re.sub(r'\sstroke(?:-width)?="[^"]*"', "", outer.group(0))
    ring = re.sub(r"^<(polygon|path)", rf'<\1 stroke="{CURRENT_RING_COLOR}" stroke-width="3"', ring)
    node = node[:middle.start()] + ring + node[outer.end():]
    with open(svg_path, "w", encoding="utf-8", newline="") as f:
        f.write(svg[:start] + node + svg[end:])


def main():
    sys.stdout.reconfigure(encoding='utf-8')

    if len(sys.argv) < 3:
        print("ERROR: Missing arguments.")
        sys.exit(1)

    json_filename = sys.argv[1]
    query = sys.argv[2]

    data_dict = get_data_dict(json_filename)
    if not data_dict:
        print("ERROR: Could not load JSON data.")
        sys.exit(1)

    # === LIGHTWEIGHT ON-DEMAND DEPTH PICKER LOOKUP ===
    if query == "--depth-options" and len(sys.argv) >= 4:
        try:
            req_json = base64.b64decode(sys.argv[3]).decode("utf-8")
            req = json.loads(req_json)
        except Exception as e:
            print(f"ERROR: Invalid depth-options config. {e}")
            sys.exit(1)

        anc_level = req.get("anc_level", 1)
        root_offsets = req.get("root_offsets", [])
        max_depth = req.get("max_depth", 0) or 0
        depth_selected = req.get("depth_selected", {})

        dummy_edges = set()
        visited_lat = set()
        dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}

        for root_off in root_offsets:
            traverse_lateral_downward(
                data_dict, root_off, dummy_edges, 1, max_depth,
                depth_selected, anc_level, visited_lat, dropdown_options
            )

        print("DROPDOWN_OPTIONS_START")
        for (a_lvl, depth_idx), child_map in sorted(dropdown_options["anc_depth"].items()):
            for off in sorted(list(child_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, child_map[off]).replace("|", "/")
                print(f"ANC_DEPTH|{a_lvl}|{depth_idx}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")
        sys.exit(0)

    # === LIGHTWEIGHT ON-DEMAND DESCENDANT PICKER LOOKUP ===
    if query == "--descendant-options" and len(sys.argv) >= 4:
        try:
            req_json = base64.b64decode(sys.argv[3]).decode("utf-8")
            req = json.loads(req_json)
        except Exception as e:
            print(f"ERROR: Invalid descendant-options config. {e}")
            sys.exit(1)

        target_query = req.get("query", "")
        descendant_layers = req.get("descendant_layers", req.get("hierarchy", 0)) or 0
        desc_cfg = req.get("descendants", {})

        terms = split_query(data_dict, target_query)[0]
        matches = [s for t in (terms if len(terms) > 1 else [target_query]) for s in find_target_synsets(data_dict, t)]
        if not matches:
            print("DROPDOWN_OPTIONS_START")
            print("DROPDOWN_OPTIONS_END")
            sys.exit(0)

        exact = [s for s in matches if s["Offset"] == target_query]
        target_offset = exact[0]["Offset"] if len(exact) == 1 else matches[0]["Offset"]

        dummy_edges = set()
        dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}
        for root in ([s["Offset"] for s in matches] if len(terms) > 1 else [target_offset]):
            traverse_downward_new(data_dict, root, dummy_edges, 1, descendant_layers, desc_cfg, set(), dropdown_options)

        print("DROPDOWN_OPTIONS_START")
        for level, child_map in sorted(dropdown_options["descendants"].items()):
            for off in sorted(list(child_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, child_map[off]).replace("|", "/")
                print(f"DESC|{level}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")
        sys.exit(0)

    # Pre-parse new-filter config so Goal (Y) is available even when X is not found
    new_filter_config = None
    goal_query = ""
    if len(sys.argv) >= 5 and sys.argv[3] == "--new-filter":
        try:
            config_json = base64.b64decode(sys.argv[4]).decode("utf-8")
            new_filter_config = json.loads(config_json)
            goal_query = new_filter_config.get("goal_query", "").strip()
        except Exception as e:
            print(f"ERROR: Invalid new-filter config. {e}")
            sys.exit(1)

    lst = prepare_list(data_dict, query, goal_query)
    if lst:
        target_synsets, resolved_start_word = [data_dict[lst["roots"][0]]], ""
    else:
        target_synsets, resolved_start_word = find_target_synsets_with_fuzzy(data_dict, query)
    if not target_synsets:
        goal_offsets_missing_x = []
        if goal_query:
            g_matches, _ = find_target_synsets_with_fuzzy(data_dict, goal_query)
            goal_offsets_missing_x = [m["Offset"] for m in g_matches]

        evidence_steps = build_evidence_steps(
            data_dict, query, None, goal_query, goal_offsets_missing_x,
            "NOT_FOUND_X", [], is_auto_mode=True
        )
        print_evidence_block(evidence_steps)
        print(f"NOT_FOUND_X|{query}")
        sys.exit(0)

    # === POLYSEMY CHECK ===
    # Verbs have many meanings (kill has 15). If exactly one meaning of X has a cause link
    # with Y, use it without asking; otherwise ask, with the cause-linked meanings first.
    if len(target_synsets) > 1 and goal_query and not lst:
        y_try = [m["Offset"] for m in find_target_synsets_with_fuzzy(data_dict, goal_query)[0]]
        linked = senses_linked_to(data_dict, [s["Offset"] for s in target_synsets], y_try)
        if len(linked) == 1:
            target_synsets = [data_dict[linked[0]]]
        elif not y_try:
            target_synsets = order_senses(data_dict, target_synsets)[:1]   # Y not found: no need to ask
    target_synsets = order_senses(data_dict, target_synsets) if target_synsets else target_synsets
    if len(target_synsets) > 1:
        exact_match = [s for s in target_synsets if s["Offset"] == query]
        if len(exact_match) == 1:
            target_synset = exact_match[0]
        else:
            print("POLYSEMY_START")
            print(f"RESOLVED_X|{resolved_start_word}")
            for s in target_synsets:
                offset = s["Offset"]
                words = ", ".join(s.get("Words", []))
                thai_words = ", ".join(s.get("ThaiWords", []))
                gloss = s.get("Gloss", "No gloss available").replace("\n", " ").replace("|", "/")
                gloss = f"{cause_link_summary(data_dict, s)}  {gloss}"
                print(f"{offset}|{words}|{thai_words}|{gloss}")
            print("POLYSEMY_END")
            sys.exit(0)
    else:
        target_synset = target_synsets[0]

    target_offset = target_synset["Offset"]
    focused_offset = target_offset
    goal_offsets = []
    resolved_goal_word = ""
    auto_status = ""
    auto_path = []
    auto_advance_snapshot = None
    edges = set()
    dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}
    expand_snapshot = {"active": False, "expand_level": 0, "ancestors": {}, "descendants": {}}
    is_auto_mode = False

    if new_filter_config is not None:
        req_focused = new_filter_config.get("focused_offset")
        if req_focused and req_focused in data_dict:
            focused_offset = req_focused

        # Resolve Goal (Y) query into matching synset offsets (with fuzzy typo recovery)
        if goal_query:
            goal_matches, resolved_goal_word = find_target_synsets_with_fuzzy(data_dict, goal_query)
            goal_offsets = [m["Offset"] for m in goal_matches]

        if lst:
            goal_offsets, resolved_goal_word = lst["goals"], ""

        if new_filter_config.get("mode") == "auto":
            is_auto_mode = True
            if lst:
                auto_status, auto_path = lst["first_status"], lst["first_path"]
                focused_offset = auto_path[-1]
                edges.update(lst["path_edges"])
            elif not goal_offsets:
                auto_status = "GOAL_NOT_FOUND"
                auto_path = [target_offset]
            else:
                up_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="up")
                if up_path:
                    auto_status = "PROVED"
                    auto_path = up_path
                    focused_offset = up_path[-1]
                    for i in range(len(up_path) - 1):
                        edges.add((up_path[i + 1], up_path[i]))
                else:
                    down_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="down")
                    if down_path:
                        auto_status = "FALSE_SUBSET"
                        auto_path = down_path
                        focused_offset = down_path[-1]
                        for i in range(len(down_path) - 1):
                            edges.add((down_path[i], down_path[i + 1]))
                    else:
                        branch_path = find_lca_branch_path(data_dict, target_offset, goal_offsets)
                        if branch_path:
                            auto_status = "FALSE_BRANCH"
                            auto_path = branch_path
                            focused_offset = branch_path[-1]
                            for i in range(len(branch_path) - 1):
                                u, v = branch_path[i], branch_path[i + 1]
                                u_parents = {h["Target"] for h in data_dict.get(u, {}).get("Causes", [])}
                                if v in u_parents:
                                    edges.add((v, u))
                                else:
                                    edges.add((u, v))
                        else:
                            auto_status = "NOT_CONNECTED"
                            auto_path = [target_offset]

            expand_level = new_filter_config.get("expand", 0)
            if expand_level is None or expand_level < 0:
                expand_level = 0

            visited_down = set()
            visited_up = set()
            for path_node in (lst["path_nodes"] if lst else auto_path):
                traverse_downward_expand(
                    data_dict, path_node, edges, 1, expand_level,
                    visited_down, dropdown_options, expand_snapshot
                )
                traverse_upward_expand(
                    data_dict, path_node, edges, 1, expand_level,
                    visited_up, dropdown_options, expand_snapshot
                )

            auto_advance_snapshot = build_auto_advance_snapshot(
                data_dict, target_offset, auto_status, auto_path,
                expand_level, expand_snapshot, dropdown_options
            )
        else:
            build_family_tree_edges_new_filter(data_dict, target_offset, edges, new_filter_config, dropdown_options, expand_snapshot)
            if lst:
                for root in lst["roots"][1:]:
                    build_family_tree_edges_new_filter(data_dict, root, edges, new_filter_config, dropdown_options, expand_snapshot)
                edges.update(lst["path_edges"])  # keep every X-Y connection visible
                # Summarise the hidden siblings / uncles / other parents along those paths as
                # "Others (+n)", the same way Auto mode does. reconcile_edges_and_others()
                # replaces the 0 with the real number of hidden nodes, or drops the marker if none.
                for path_node in lst["path_nodes"]:
                    entry = data_dict.get(path_node)
                    if not entry:
                        continue
                    if entry.get("CausedBy"):
                        edges.add((path_node, f"OTHERS_DES_OF_{path_node}_0"))
                    if entry.get("Causes"):
                        edges.add((f"OTHERS_ANC_OF_{path_node}_0", path_node))
    else:
        max_children = parse_limit(sys.argv[3]) if len(sys.argv) > 3 else None
        max_grandchildren = parse_limit(sys.argv[4]) if len(sys.argv) > 4 else None
        max_great_grandchildren = parse_limit(sys.argv[5]) if len(sys.argv) > 5 else None
        max_siblings = parse_limit(sys.argv[6]) if len(sys.argv) > 6 else None
        max_nephews = parse_limit(sys.argv[7]) if len(sys.argv) > 7 else None
        max_uncles = parse_limit(sys.argv[8]) if len(sys.argv) > 8 else None
        max_cousins = parse_limit(sys.argv[9]) if len(sys.argv) > 9 else None
        max_great_uncles = parse_limit(sys.argv[10]) if len(sys.argv) > 10 else None
        max_first_cousins_once_removed = parse_limit(sys.argv[11]) if len(sys.argv) > 11 else None
        hierarchy_level = parse_limit(sys.argv[12]) if len(sys.argv) > 12 else None

        build_family_tree_edges(
            data_dict, target_offset, edges,
            max_children, max_grandchildren, max_great_grandchildren,
            max_siblings, max_nephews, max_uncles, max_cousins,
            max_great_uncles, max_first_cousins_once_removed,
            hierarchy_level
        )

    edges = reconcile_edges_and_others(data_dict, target_offset, edges, connect_visible_nodes=True)

    dot = graphviz.Digraph(name="Tree")
    # Upside down (bottom-to-top) so causers sit above their effects, like the Cause-Effect viewer.
    # Edges are stored effect -> causer ("up" = Causes), so dir=back draws the arrow causer -> effect.
    dot.attr(rankdir='BT', ranksep='1.2', nodesep='0.35', splines='polyline', concentrate='true')
    dot.attr('node', shape='box', fontname='Tahoma', style='round,filled', fillcolor='#F9F9F9')
    dot.attr('edge', fontname='Tahoma', color='#555555', dir='back')

    all_nodes = set()
    all_nodes.add(target_offset)
    for parent_offset, child_offset in edges:
        all_nodes.add(parent_offset)
        all_nodes.add(child_offset)

    if focused_offset not in all_nodes:
        focused_offset = target_offset

    proof_path_edges = set()
    is_proved = False
    for g_off in goal_offsets:
        if g_off in all_nodes:
            if g_off == target_offset:
                is_proved = True
            else:
                p_edges = get_proof_path_edges(edges, g_off, target_offset)
                if p_edges:
                    proof_path_edges.update(p_edges)
                    is_proved = True

    proven_x = set()
    if lst:
        all_nodes.update(lst["roots"])
        for x_off, y_off in lst["proven"]:
            proven_x.add(x_off)
            proof_path_edges.update(get_proof_path_edges(edges, y_off, x_off))

    # ------------------------------------------
    # NODE COLOURS
    #   Fill   = role:    X (start) light blue, Y (goal) light amber - never changes with the answer
    #   Border = verdict: green = proved, red = disproved, plain role colour = no verdict yet
    #   Current node = the same dark-blue ring around any node, outside its own border
    # ------------------------------------------
    X_FILL, X_NEUTRAL = "#BBDEFB", "#1E88E5"
    Y_FILL, Y_NEUTRAL = "#FFE0B2", "#FB8C00"
    TRUE_BORDER, FALSE_BORDER = "#00C853", "#E53935"

    if lst:
        overall_verdict = bool(lst.get("result"))
        x_nodes = set(lst["roots"])
    else:
        if is_proved or auto_status == "PROVED":
            overall_verdict = True
        elif auto_status in ("FALSE_SUBSET", "FALSE_BRANCH", "NOT_CONNECTED"):
            overall_verdict = False
        else:
            overall_verdict = None  # Manual mode before reaching Y, or Y not found
        x_nodes = {target_offset}

    def verdict_border(verdict, neutral):
        if verdict is True:
            return TRUE_BORDER
        if verdict is False:
            return FALSE_BORDER
        return neutral

    for node_id in sorted(list(all_nodes)):
        label = get_node_label(data_dict, node_id)
        is_focus = node_id == focused_offset
        ring = " peripheries=3" if is_focus else ""  # finished by draw_current_node_ring()
        if node_id in x_nodes:
            x_verdict = (node_id in proven_x) if lst else overall_verdict
            border = verdict_border(x_verdict, X_NEUTRAL)
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="{X_FILL}" color="{border}" penwidth=3{ring}]')
        elif node_id in goal_offsets:
            reached = is_focus and not lst and overall_verdict is None
            border = TRUE_BORDER if reached else verdict_border(overall_verdict, Y_NEUTRAL)
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="{Y_FILL}" color="{border}" penwidth=3{ring}]')
        else:
            dot.body.append(f'\t"{node_id}" [label="{label}"{ring}]')

    false_path_edges = set()
    if auto_status in ("FALSE_SUBSET", "FALSE_BRANCH") and len(auto_path) > 1:
        for i in range(len(auto_path) - 1):
            u, v = auto_path[i], auto_path[i + 1]
            if (u, v) in edges:
                false_path_edges.add((u, v))
            elif (v, u) in edges:
                false_path_edges.add((v, u))

    if lst:
        false_path_edges = lst["false_edges"] & edges

    sorted_edges = sorted(list(edges), key=lambda x: (str(x[0]), str(x[1])), reverse=True)

    for parent_offset, child_offset in sorted_edges:
        if (parent_offset, child_offset) in proof_path_edges:
            dot.body.append(f'\t"{parent_offset}" -> "{child_offset}" [color="#00C853" penwidth=3.5]')
        elif (parent_offset, child_offset) in false_path_edges:
            dot.body.append(f'\t"{parent_offset}" -> "{child_offset}" [color="#E53935" penwidth=3 style="dashed"]')
        else:
            dot.body.append(f'\t"{parent_offset}" -> "{child_offset}"')

    real_synsets = [n for n in all_nodes if not str(n).startswith("OTHERS_")]
    other_synsets = sorted([n for n in real_synsets if n != focused_offset], reverse=True)
    ordered_synsets = [focused_offset] + other_synsets

    focused_entry = data_dict.get(focused_offset, {})
    raw_parents = [h["Target"] for h in focused_entry.get("Causes", [])]
    raw_children = [h["Target"] for h in focused_entry.get("CausedBy", [])]

    focused_parents = [p for p in raw_parents if p in all_nodes] + [p for p in raw_parents if p not in all_nodes]
    focused_children = [c for c in raw_children if c in all_nodes] + [c for c in raw_children if c not in all_nodes]

    # Co-parts (Left / Right) come from EVERY whole of the focused node, not only the first one
    # (e.g. Eurasia is a part of both eastern_hemisphere and northern_hemisphere).
    shown_wholes = [p for p in focused_parents if p in all_nodes]
    focused_siblings = []
    for nav_parent in (shown_wholes or focused_parents):
        for h in data_dict.get(nav_parent, {}).get("CausedBy", []):
            if h["Target"] not in focused_siblings:
                focused_siblings.append(h["Target"])

    evidence_steps = build_evidence_steps(
        data_dict,
        resolved_start_word or query,
        target_offset,
        resolved_goal_word or goal_query,
        goal_offsets,
        auto_status,
        auto_path,
        is_auto_mode=is_auto_mode,
        focused_offset=focused_offset
    )

    output_filename = f"cause_proof_{target_offset}"
    try:
        dot.render(output_filename, format="svg", view=False)
        output_path = os.path.abspath(output_filename + ".svg")
        draw_current_node_ring(output_path, focused_offset)

        print("NAV_START")
        print(f"ROOT|{target_offset}")
        print(f"FOCUSED|{focused_offset}")
        print(f"RESOLVED_X|{resolved_start_word}")
        print(f"RESOLVED_Y|{resolved_goal_word}")
        print(f"GOAL_OFFSETS|{','.join(goal_offsets)}")
        print(f"AUTO_STATUS|{auto_status}")
        print(f"AUTO_PATH|{','.join(auto_path)}")
        print(f"PARENTS|{','.join(focused_parents)}")
        for p_off in focused_parents:
            p_label = format_parent_menu_option(data_dict, p_off).replace("|", "/")
            print(f"PARENT_OPT|{p_off}|{p_label}")
        print(f"CHILDREN|{','.join(focused_children)}")
        print(f"SIBLINGS|{','.join(focused_siblings)}")
        print("NAV_END")

        print_evidence_block(lst["evidence"] if lst else evidence_steps)
        if lst:
            print(lst["summary"])

        if auto_advance_snapshot is not None:
            print("AUTO_SNAPSHOT_START")
            print(f"ANC_LAYERS|{auto_advance_snapshot['anc_layers']}")
            print(f"DESC_LAYERS|{auto_advance_snapshot['desc_layers']}")
            for level, offsets in sorted(auto_advance_snapshot["anc_selected"].items()):
                for off in sorted(list(offsets), reverse=True):
                    print(f"ANC_SEL|{level}|{off}")
            for level, d_val in sorted(auto_advance_snapshot["anc_depths"].items()):
                print(f"ANC_DEPTH|{level}|{d_val}")
            for level, depth_map in sorted(auto_advance_snapshot.get("anc_depth_selected", {}).items()):
                for depth_idx, offsets in sorted(depth_map.items()):
                    for off in sorted(offsets):
                        print(f"ANC_DEPTH_SEL|{level}|{depth_idx}|{off}")
            for level, offsets in sorted(auto_advance_snapshot["desc_selected"].items()):
                for off in sorted(list(offsets), reverse=True):
                    print(f"DESC_SEL|{level}|{off}")
            print("AUTO_SNAPSHOT_END")

        if expand_snapshot["active"]:
            print("SNAPSHOT_START")
            print(f"EXPAND_LEVEL|{expand_snapshot['expand_level']}")
            for level, offsets in sorted(expand_snapshot["ancestors"].items()):
                for off in sorted(list(offsets), reverse=True):
                    print(f"ANC|{level}|{off}")
            for level, offsets in sorted(expand_snapshot["descendants"].items()):
                for off in sorted(list(offsets), reverse=True):
                    print(f"DESC|{level}|{off}")
            print("SNAPSHOT_END")

        print("SYNSETS_START")
        for synset_id in ordered_synsets:
            print(get_synset_payload(data_dict, synset_id))
        print("SYNSETS_END")

        print("DROPDOWN_OPTIONS_START")
        for level, child_map in sorted(dropdown_options["ancestors"].items()):
            for off in sorted(list(child_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, child_map[off]).replace("|", "/")
                print(f"ANC|{level}|{off}|{display_text}")

        for level, child_map in sorted(dropdown_options["descendants"].items()):
            for off in sorted(list(child_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, child_map[off]).replace("|", "/")
                print(f"DESC|{level}|{off}|{display_text}")

        for (anc_level, depth_idx), child_map in sorted(dropdown_options["anc_depth"].items()):
            for off in sorted(list(child_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, child_map[off]).replace("|", "/")
                print(f"ANC_DEPTH|{anc_level}|{depth_idx}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")

        print(f"SUCCESS:{output_path}")
    except Exception as e:
        print(f"ERROR: Graphviz rendering failed. {e}")
        sys.exit(1)


# ==========================================
# SERVER MODE: load the graph once, then answer many requests
# ==========================================
# Started by the C# app as:  python backend.py --server <json_file>
# Startup prints one line:   READY|<synset count>|<seconds>   or   LOAD_ERROR|<message>
# Each request is one line:  REQ|<base64 arg1>|<base64 arg2>|...   (the same args as a normal run)
# Each reply is one line:    RESP|<base64 stdout>|<base64 stderr>|<exit code>
def _b64(text):
    return base64.b64encode(text.encode("utf-8")).decode("ascii")


def run_server(json_filename):
    real_stdout = sys.stdout
    real_stdin = sys.stdin

    started = time.time()
    try:
        data_dict = get_data_dict(json_filename)
        if not data_dict:
            raise ValueError(f"Could not load {json_filename}")
        get_vocab(data_dict)
        get_word_index(data_dict)
    except Exception as e:
        real_stdout.write(f"LOAD_ERROR|{str(e).replace(chr(10), ' ')}\n")
        real_stdout.flush()
        return
    real_stdout.write(f"READY|{len(data_dict)}|{time.time() - started:.2f}\n")
    real_stdout.flush()

    while True:
        line = real_stdin.readline()
        if not line:
            break  # the C# app closed the pipe: exit quietly
        line = line.strip()
        if line == "QUIT":
            break
        if not line.startswith("REQ|"):
            continue

        out_buf = io.TextIOWrapper(io.BytesIO(), encoding="utf-8", newline="\n")
        err_buf = io.TextIOWrapper(io.BytesIO(), encoding="utf-8", newline="\n")
        code = 0
        try:
            args = [base64.b64decode(a).decode("utf-8") for a in line[4:].split("|") if a]
            sys.argv = [sys.argv[0]] + args
            sys.stdout, sys.stderr = out_buf, err_buf
            main()
        except SystemExit as e:
            code = e.code if isinstance(e.code, int) else (0 if e.code is None else 1)
        except Exception:
            code = 1
            err_buf.write(traceback.format_exc())
        finally:
            sys.stdout, sys.stderr = real_stdout, sys.__stderr__

        out_buf.flush()
        err_buf.flush()
        out_text = out_buf.buffer.getvalue().decode("utf-8")
        err_text = err_buf.buffer.getvalue().decode("utf-8")
        real_stdout.write(f"RESP|{_b64(out_text)}|{_b64(err_text)}|{code}\n")
        real_stdout.flush()


if __name__ == "__main__":
    if len(sys.argv) >= 3 and sys.argv[1] == "--server":
        sys.stdin.reconfigure(encoding="utf-8")
        run_server(sys.argv[2])
    else:
        main()
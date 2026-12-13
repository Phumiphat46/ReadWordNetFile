import argparse
import base64
import difflib
import io
import json
import graphviz
import os
import sys
import time
import traceback


# ==========================================
# IN-MEMORY CACHE (used by --server mode)
# The 100 MB JSON is parsed once and reused until the file changes on disk.
# ==========================================
_DATA_CACHE = {"key": None, "data": None}
_INDEX_CACHE = {"id": None, "index": None}


def get_data_dict(filename):
    try:
        st = os.stat(filename)
    except OSError:
        print(f"ERROR: Could not find {filename}")
        return None
    key = (os.path.abspath(filename), st.st_mtime, st.st_size)
    if _DATA_CACHE["key"] != key:
        raw = load_json_data(filename)
        if not raw:
            return None
        _DATA_CACHE["data"] = {item["Offset"]: item for item in raw}
        _DATA_CACHE["key"] = key
        _INDEX_CACHE["id"] = None
    return _DATA_CACHE["data"]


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

    index = {
        "order": order,
        "eng": eng,
        "thai": thai,
        # Fuzzy vocabularies: display form -> stored keys (same text the old code compared against)
        "eng_fuzzy": sorted({k.replace("_", " ") for k in eng}),
        "thai_fuzzy": sorted({k.replace("_", " ") for k in thai}),
    }
    _INDEX_CACHE["id"] = id(data_dict)
    _INDEX_CACHE["index"] = index
    return index


def load_json_data(filename):
    if not os.path.exists(filename):
        print(f"ERROR: Could not find {filename}")
        return None
    with open(filename, 'r', encoding='utf-8') as f:
        return json.load(f)


# Retrieves a list of ALL matching synsets (with fuzzy typo fallback).
# Same rules as before (offset, English words with space/underscore, Thai words), but through
# the cached word index instead of scanning all synsets each time.
def english_verb_lemmas(word):
    w = word.strip().lower()
    if w.startswith("to "):
        w = w[3:].strip()
    if not w or not w.isascii():
        return []
    head, _, rest = w.partition(" ")          # inflect only the first word: "running off" -> "run off"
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
                cands.append(stem[:-1])        # running -> run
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

    # English verb forms: "to kill", "kills", "killed", "killing" -> "kill"
    for lemma in english_verb_lemmas(query_lower):
        matches = collect([lemma, lemma.replace(" ", "_")], [])
        if matches:
            return matches, lemma

    # Thai verb written as a noun: "การวิ่ง" -> "วิ่ง"
    for prefix in ("การ", "ความ"):
        if query_clean.startswith(prefix) and len(query_clean) > len(prefix):
            matches = collect([], [query_clean[len(prefix):]])
            if matches:
                return matches, query_clean[len(prefix):]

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


MAX_THAI_IN_LABEL = 4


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
            # Verbs often have many Thai words (die has 22): show the first few, count the rest.
            # The full list is still in the Entities tab details.
            thai_display = ", ".join(thai_words[:MAX_THAI_IN_LABEL])
            if len(thai_words) > MAX_THAI_IN_LABEL:
                thai_display += f" (+{len(thai_words) - MAX_THAI_IN_LABEL})"
            label = f"{offset}: {thai_display}\\n({english_word})"
            if source:
                label += f"\\n{source}"
            return label
        else:
            return f"{offset}: {english_word}"

    return f"{offset}: unknown"


# Helper function to format a target offset as a clickable link with its Thai word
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


# Builds a pipe-delimited string with both button text and full details (Holonyms & Meronyms) for C#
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

        # Format immediate wholes (HolonymsPart) and parts (MeronymsPart) with Thai words and links
        holo_ids = [h["Target"] for h in entry.get("Hypernyms", [])]
        mero_ids = [m["Target"] for m in entry.get("Hyponyms", [])]

        holo_links = [format_synset_link(data_dict, h_id) for h_id in holo_ids]
        mero_links = [format_synset_link(data_dict, m_id) for m_id in mero_ids]

        holo_str = ", ".join(holo_links) if holo_links else "None"
        mero_str = f"{len(mero_links)} synset(s)" + (f" ({', '.join(mero_links)})" if mero_links else "")

        return f"{offset}|{btn_text}|{all_eng}|{thai_display}|{source}|{gloss}|{holo_str}|{mero_str}"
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


def format_whole_menu_option(data_dict, offset):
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


def format_depth_dropdown_option(data_dict, offset, whole_offsets):
    base_text = format_dropdown_option(data_dict, offset)
    whole_names = []
    for w_off in sorted(list(whole_offsets)):
        w_entry = data_dict.get(w_off)
        if w_entry:
            w_words = w_entry.get("Words", [w_off])
            whole_names.append(w_words[0] if w_words else w_off)
        else:
            whole_names.append(w_off)

    if whole_names:
        return f"{base_text}  [Parent: {', '.join(whole_names)}]"
    return base_text


# ==========================================
# LEGACY FILTER (tpFilter) TRAVERSAL HELPERS
# ==========================================
def build_part_whole_edges(
    data_dict, target_offset, edges, visited, target_offset_ref,
    max_parts=None, max_indirect_parts=None, max_co_parts=None, max_indirect_co_parts=None
):
    if target_offset in visited:
        return
    visited.add(target_offset)

    entry = data_dict.get(target_offset)
    if not entry:
        return

    all_parts = entry.get("Hyponyms", [])

    if target_offset == target_offset_ref and max_parts is not None and len(all_parts) > max_parts:
        shown_parts = all_parts[:max_parts]
        hidden_count = len(all_parts) - max_parts
        if hidden_count > 0:
            edges.add((target_offset, f"OTHERS_{target_offset}_{hidden_count}"))
    else:
        shown_parts = all_parts

    for part in shown_parts:
        part_offset = part["Target"]
        edges.add((target_offset, part_offset))

        part_entry = data_dict.get(part_offset)
        if part_entry and target_offset == target_offset_ref:
            all_indirect_parts = part_entry.get("Hyponyms", [])

            if max_indirect_parts is not None and len(all_indirect_parts) > max_indirect_parts:
                shown_indirect_parts = all_indirect_parts[:max_indirect_parts]
                hidden_indirect_count = len(all_indirect_parts) - max_indirect_parts
                if hidden_indirect_count > 0:
                    edges.add((part_offset, f"OTHERS_{part_offset}_{hidden_indirect_count}"))
            else:
                shown_indirect_parts = all_indirect_parts

            for indirect_part in shown_indirect_parts:
                edges.add((part_offset, indirect_part["Target"]))

    for whole_hyp in entry.get("Hypernyms", []):
        whole_offset = whole_hyp["Target"]
        edges.add((whole_offset, target_offset))

        whole_entry = data_dict.get(whole_offset)
        if whole_entry:
            all_co_parts = whole_entry.get("Hyponyms", [])
            actual_co_parts = [p for p in all_co_parts if p["Target"] != target_offset_ref]

            if target_offset == target_offset_ref and max_co_parts is not None and len(actual_co_parts) > max_co_parts:
                shown_co_parts = actual_co_parts[:max_co_parts]
                hidden_count = len(actual_co_parts) - max_co_parts
                if hidden_count > 0:
                    edges.add((whole_offset, f"OTHERS_{whole_offset}_{hidden_count}"))
            else:
                shown_co_parts = actual_co_parts

            for co_part in shown_co_parts:
                edges.add((whole_offset, co_part["Target"]))

            if target_offset == target_offset_ref:
                for indirect_whole_hyp in whole_entry.get("Hypernyms", []):
                    indirect_whole_offset = indirect_whole_hyp["Target"]
                    edges.add((indirect_whole_offset, whole_offset))

                    indirect_whole_entry = data_dict.get(indirect_whole_offset)
                    if indirect_whole_entry:
                        all_indirect_co_parts = indirect_whole_entry.get("Hyponyms", [])
                        actual_indirect_co_parts = [p for p in all_indirect_co_parts if p["Target"] != whole_offset]

                        if max_indirect_co_parts is not None and len(actual_indirect_co_parts) > max_indirect_co_parts:
                            shown_indirect_co_parts = actual_indirect_co_parts[:max_indirect_co_parts]
                            hidden_indirect_count = len(actual_indirect_co_parts) - max_indirect_co_parts
                            if hidden_indirect_count > 0:
                                edges.add((indirect_whole_offset, f"OTHERS_{indirect_whole_offset}_{hidden_indirect_count}"))
                        else:
                            shown_indirect_co_parts = actual_indirect_co_parts

                        for indirect_co_part in shown_indirect_co_parts:
                            edges.add((indirect_whole_offset, indirect_co_part["Target"]))


# ==========================================
# NEW FILTER (tpNewFilter) TRAVERSAL HELPERS
# ==========================================
def traverse_lateral_downward(
    data_dict, current_offset, edges, current_depth, max_depth,
    depth_selected, whole_level, visited, dropdown_options
):
    if (whole_level, current_offset, current_depth) in visited:
        return
    visited.add((whole_level, current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    meronyms = entry.get("Hyponyms", [])

    if current_depth > max_depth:
        if len(meronyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(meronyms)}"))
        return

    depth_bucket = dropdown_options["anc_depth"].setdefault((whole_level, current_depth), {})
    for mero in meronyms:
        depth_bucket.setdefault(mero["Target"], set()).add(current_offset)

    # Only the nodes ticked in the "Depth N" picker are drawn. Nothing ticked = nothing drawn:
    # the hidden nodes are summarised as "Others (+N more)" (this used to mean "show all").
    selected_at_depth = set(depth_selected.get(str(current_depth), [])) if depth_selected else set()
    shown_meros = [m for m in meronyms if m["Target"] in selected_at_depth]
    remaining = len(meronyms) - len(shown_meros)
    if remaining > 0:
        edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))

    for part_mero in shown_meros:
        part_offset = part_mero["Target"]
        edges.add((current_offset, part_offset))
        traverse_lateral_downward(
            data_dict, part_offset, edges, current_depth + 1, max_depth,
            depth_selected, whole_level, visited, dropdown_options
        )


def traverse_downward_new(data_dict, current_offset, edges, current_depth, max_depth, part_cfg, visited_down, dropdown_options):
    if (current_offset, current_depth) in visited_down:
        return
    visited_down.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    meronyms = entry.get("Hyponyms", [])

    if current_depth > max_depth:
        if len(meronyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(meronyms)}"))
        return

    part_bucket = dropdown_options["descendants"].setdefault(current_depth, {})
    for mero in meronyms:
        part_bucket.setdefault(mero["Target"], set()).add(current_offset)

    cfg = part_cfg.get(str(current_depth), {})
    show_parts = cfg.get("show_descendants", True)
    use_custom = cfg.get("use_custom_selection", False)
    selected_parts = set(cfg.get("selected_descendants", []))

    if not show_parts:
        shown_meros = []
    elif use_custom:
        shown_meros = [m for m in meronyms if m["Target"] in selected_parts]
    else:
        shown_meros = meronyms

    remaining = len(meronyms) - len(shown_meros)
    if remaining > 0:
        edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))

    for mero in shown_meros:
        part_offset = mero["Target"]
        edges.add((current_offset, part_offset))
        traverse_downward_new(data_dict, part_offset, edges, current_depth + 1, max_depth, part_cfg, visited_down, dropdown_options)


def traverse_upward_new(data_dict, current_offset, edges, current_depth, max_depth, whole_cfg, visited_up, visited_lat, dropdown_options):
    if (current_offset, current_depth) in visited_up:
        return
    visited_up.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    holonyms = entry.get("Hypernyms", [])

    if current_depth > max_depth:
        if len(holonyms) > 0:
            edges.add((f"OTHERS_ANC_OF_{current_offset}_{len(holonyms)}", current_offset))
        return

    cfg = whole_cfg.get(str(current_depth), {})
    show_other = cfg.get("show_other_children", True)
    selected_other = set(cfg.get("selected_other_children", []))
    lateral_depth = cfg.get("depth", 0) or 0
    depth_selected = cfg.get("depth_selected", {})

    for whole_holo in holonyms:
        whole_offset = whole_holo["Target"]
        edges.add((whole_offset, current_offset))

        whole_entry = data_dict.get(whole_offset)
        if whole_entry:
            all_co_parts = whole_entry.get("Hyponyms", [])
            actual_co_parts = [m for m in all_co_parts if m["Target"] != current_offset]

            whole_bucket = dropdown_options["ancestors"].setdefault(current_depth, {})
            for co_part_mero in actual_co_parts:
                whole_bucket.setdefault(co_part_mero["Target"], set()).add(whole_offset)

            if show_other and selected_other:
                displayed_co_parts = [m for m in actual_co_parts if m["Target"] in selected_other]
            else:
                displayed_co_parts = []

            rem_co_parts = len(actual_co_parts) - len(displayed_co_parts)
            if rem_co_parts > 0:
                edges.add((whole_offset, f"OTHERS_{whole_offset}_{rem_co_parts}"))

            for co_part_mero in displayed_co_parts:
                co_part_offset = co_part_mero["Target"]
                edges.add((whole_offset, co_part_offset))

                traverse_lateral_downward(
                    data_dict, co_part_offset, edges, 1, lateral_depth,
                    depth_selected, current_depth, visited_lat, dropdown_options
                )

            traverse_upward_new(data_dict, whole_offset, edges, current_depth + 1, max_depth, whole_cfg, visited_up, visited_lat, dropdown_options)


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

    meronyms = entry.get("Hyponyms", [])

    if current_depth > expand_level:
        if len(meronyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(meronyms)}"))
        return

    part_bucket = dropdown_options["descendants"].setdefault(current_depth, {})
    for mero in meronyms:
        part_bucket.setdefault(mero["Target"], set()).add(current_offset)

    shown_meros = meronyms[:expand_level]
    remaining = len(meronyms) - len(shown_meros)
    if remaining > 0:
        edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))

    for mero in shown_meros:
        part_offset = mero["Target"]
        expand_snapshot["descendants"].setdefault(current_depth, set()).add(part_offset)
        edges.add((current_offset, part_offset))
        traverse_downward_expand(
            data_dict, part_offset, edges, current_depth + 1, expand_level, visited_down, dropdown_options, expand_snapshot
        )


def traverse_upward_expand(data_dict, current_offset, edges, current_depth, expand_level, visited_up, dropdown_options, expand_snapshot):
    if (current_offset, current_depth) in visited_up:
        return
    visited_up.add((current_offset, current_depth))

    entry = data_dict.get(current_offset)
    if not entry:
        return

    holonyms = entry.get("Hypernyms", [])

    if current_depth > expand_level:
        if len(holonyms) > 0:
            edges.add((f"OTHERS_ANC_OF_{current_offset}_{len(holonyms)}", current_offset))
        return

    for whole_holo in holonyms:
        whole_offset = whole_holo["Target"]
        edges.add((whole_offset, current_offset))

        whole_entry = data_dict.get(whole_offset)
        if whole_entry:
            all_co_parts = whole_entry.get("Hyponyms", [])
            actual_co_parts = [m for m in all_co_parts if m["Target"] != current_offset]

            whole_bucket = dropdown_options["ancestors"].setdefault(current_depth, {})
            for co_part_mero in actual_co_parts:
                whole_bucket.setdefault(co_part_mero["Target"], set()).add(whole_offset)

            displayed_co_parts = actual_co_parts[:expand_level]
            rem_co_parts = len(actual_co_parts) - len(displayed_co_parts)
            if rem_co_parts > 0:
                edges.add((whole_offset, f"OTHERS_{whole_offset}_{rem_co_parts}"))

            for co_part_mero in displayed_co_parts:
                co_part_offset = co_part_mero["Target"]
                expand_snapshot["ancestors"].setdefault(current_depth, set()).add(co_part_offset)
                edges.add((whole_offset, co_part_offset))

                co_part_entry = data_dict.get(co_part_offset)
                if co_part_entry:
                    co_part_meros = co_part_entry.get("Hyponyms", [])
                    if len(co_part_meros) > 0:
                        edges.add((co_part_offset, f"OTHERS_DES_OF_{co_part_offset}_{len(co_part_meros)}"))

            traverse_upward_expand(
                data_dict, whole_offset, edges, current_depth + 1, expand_level, visited_up, dropdown_options, expand_snapshot
            )


def build_part_whole_edges_new_filter(data_dict, target_offset, edges, config, dropdown_options, expand_snapshot):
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
    whole_layers = config.get("ancestor_layers", fallback_hierarchy)
    part_layers = config.get("descendant_layers", fallback_hierarchy)

    if whole_layers is None or whole_layers < 0:
        whole_layers = 0
    if part_layers is None or part_layers < 0:
        part_layers = 0

    whole_cfg = config.get("ancestors", {})
    part_cfg = config.get("descendants", {})

    traverse_downward_new(data_dict, target_offset, edges, 1, part_layers, part_cfg, set(), dropdown_options)
    traverse_upward_new(data_dict, target_offset, edges, 1, whole_layers, whole_cfg, set(), set(), dropdown_options)


# ==========================================
# DAG POST-PROCESSING (EDGE & "OTHERS" SYNC)
# ==========================================
def reconcile_edges_and_others(data_dict, target_offset, edges, connect_visible_nodes=True):
    real_edges = set()
    other_whole_nodes = set()
    other_part_nodes = set()

    for u, v in edges:
        if str(u).startswith("OTHERS_ANC_OF_"):
            other_whole_nodes.add(v)
        elif str(v).startswith("OTHERS_"):
            other_part_nodes.add(u)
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
            for whole_holo in entry.get("Hypernyms", []):
                whole_id = whole_holo["Target"]
                if whole_id in real_nodes:
                    real_edges.add((whole_id, node_id))

    displayed_wholes = {}
    displayed_parts = {}
    for u, v in real_edges:
        displayed_parts.setdefault(u, set()).add(v)
        displayed_wholes.setdefault(v, set()).add(u)

    final_edges = set(real_edges)

    for node_id in other_whole_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_wholes = {h["Target"] for h in entry.get("Hypernyms", [])}
        hidden_wholes = len(all_wholes - displayed_wholes.get(node_id, set()))
        if hidden_wholes > 0:
            final_edges.add((f"OTHERS_ANC_OF_{node_id}_{hidden_wholes}", node_id))

    for node_id in other_part_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_parts = {m["Target"] for m in entry.get("Hyponyms", [])}
        hidden_parts = len(all_parts - displayed_parts.get(node_id, set()))
        if hidden_parts > 0:
            final_edges.add((node_id, f"OTHERS_DES_OF_{node_id}_{hidden_parts}"))

    return final_edges


def parse_limit(val):
    if val is None:
        return None
    try:
        v = int(val)
        return v if v >= 0 else None
    except ValueError:
        return None


def main():
    try:
        sys.stdout.reconfigure(encoding='utf-8')
    except (AttributeError, ValueError):
        pass

    parser = argparse.ArgumentParser()
    parser.add_argument("--query", required=True)
    parser.add_argument("--json", default="Test_case_eastern_hemisphere_to_paris.json")
    parser.add_argument("--new-filter", dest="new_filter", default=None)
    parser.add_argument("--p", type=int, default=None)
    parser.add_argument("--ip", type=int, default=None)
    parser.add_argument("--cp", type=int, default=None)
    parser.add_argument("--icp", type=int, default=None)
    parser.add_argument("--poly_idx", type=int, default=-1)
    args = parser.parse_args()

    # Cached: in --server mode the JSON is only parsed for the first request
    data_dict = get_data_dict(args.json)
    if not data_dict:
        sys.exit(1)

    # === LIGHTWEIGHT ON-DEMAND DEPTH PICKER LOOKUP ===
    if args.query == "--depth-options" and args.new_filter:
        try:
            req_json = base64.b64decode(args.new_filter).decode("utf-8")
            req = json.loads(req_json)
        except Exception as e:
            print(f"ERROR: Invalid depth-options config. {e}")
            sys.exit(1)

        whole_level = req.get("anc_level", 1)
        root_offsets = req.get("root_offsets", [])
        max_depth = req.get("max_depth", 0) or 0
        depth_selected = req.get("depth_selected", {})

        dummy_edges = set()
        visited_lat = set()
        dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}

        for root_off in root_offsets:
            traverse_lateral_downward(
                data_dict, root_off, dummy_edges, 1, max_depth,
                depth_selected, whole_level, visited_lat, dropdown_options
            )

        print("DROPDOWN_OPTIONS_START")
        for (w_lvl, depth_idx), part_map in sorted(dropdown_options["anc_depth"].items()):
            for off in sorted(list(part_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, part_map[off]).replace("|", "/")
                print(f"ANC_DEPTH|{w_lvl}|{depth_idx}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")
        sys.exit(0)

    # === LIGHTWEIGHT ON-DEMAND PART PICKER LOOKUP ===
    if args.query == "--descendant-options" and args.new_filter:
        try:
            req_json = base64.b64decode(args.new_filter).decode("utf-8")
            req = json.loads(req_json)
        except Exception as e:
            print(f"ERROR: Invalid descendant-options config. {e}")
            sys.exit(1)

        target_query = req.get("query", "")
        part_layers = req.get("descendant_layers", req.get("hierarchy", 0)) or 0
        part_cfg = req.get("descendants", {})

        matches = find_target_synsets(data_dict, target_query)
        if not matches:
            print("DROPDOWN_OPTIONS_START")
            print("DROPDOWN_OPTIONS_END")
            sys.exit(0)

        exact = [s for s in matches if s["Offset"] == target_query]
        target_offset = exact[0]["Offset"] if len(exact) == 1 else matches[0]["Offset"]

        dummy_edges = set()
        dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}
        traverse_downward_new(data_dict, target_offset, dummy_edges, 1, part_layers, part_cfg, set(), dropdown_options)

        print("DROPDOWN_OPTIONS_START")
        for level, part_map in sorted(dropdown_options["descendants"].items()):
            for off in sorted(list(part_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, part_map[off]).replace("|", "/")
                print(f"DESC|{level}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")
        sys.exit(0)

    target_synsets, _ = find_target_synsets_with_fuzzy(data_dict, args.query)
    if not target_synsets:
        print(f"ERROR: Could not find '{args.query}' in the dataset.")
        sys.exit(1)

    if len(target_synsets) > 1 and args.poly_idx == -1:
        exact_match = [s for s in target_synsets if s["Offset"] == args.query.strip()]
        if len(exact_match) == 1:
            target_synset = exact_match[0]
        else:
            print("POLYSEMY_START")
            for synset in target_synsets:
                words = ", ".join(synset.get("Words", []))
                thai_words = ", ".join(synset.get("ThaiWords", []))
                gloss = synset.get("Gloss", "No gloss available").replace("\n", " ")
                print(f"{synset['Offset']}||{words}||{thai_words}||{gloss}")
            print("POLYSEMY_END")
            sys.exit(0)
    else:
        poly_idx = args.poly_idx if args.poly_idx >= 0 else 0
        target_synset = target_synsets[poly_idx if poly_idx < len(target_synsets) else 0]

    target_offset = target_synset["Offset"]
    focused_offset = target_offset
    edges = set()
    dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}
    expand_snapshot = {"active": False, "expand_level": 0, "ancestors": {}, "descendants": {}}

    if args.new_filter:
        try:
            config_json = base64.b64decode(args.new_filter).decode("utf-8")
            new_filter_config = json.loads(config_json)
        except Exception as e:
            print(f"ERROR: Invalid new-filter config. {e}")
            sys.exit(1)

        req_focused = new_filter_config.get("focused_offset")
        if req_focused and req_focused in data_dict:
            focused_offset = req_focused

        build_part_whole_edges_new_filter(
            data_dict, target_offset, edges, new_filter_config, dropdown_options, expand_snapshot
        )
    else:
        max_p = parse_limit(args.p)
        max_ip = parse_limit(args.ip)
        max_cp = parse_limit(args.cp)
        max_icp = parse_limit(args.icp)
        visited = set()
        build_part_whole_edges(data_dict, target_offset, edges, visited, target_offset, max_p, max_ip, max_cp, max_icp)

    edges = reconcile_edges_and_others(data_dict, target_offset, edges, connect_visible_nodes=True)

    dot = graphviz.Digraph(name="Tree")
    dot.attr(ranksep='1.5', nodesep='0.35', splines='polyline', concentrate='true')
    dot.attr('node', shape='box', fontname='Tahoma', style='round,filled', fillcolor='#F9F9F9')
    dot.attr('edge', fontname='Tahoma', color='#555555')

    all_nodes = set()
    all_nodes.add(target_offset)
    for whole_offset, part_offset in edges:
        all_nodes.add(whole_offset)
        all_nodes.add(part_offset)

    if focused_offset not in all_nodes:
        focused_offset = target_offset

    for node_id in sorted(list(all_nodes)):
        label = get_node_label(data_dict, node_id)
        if node_id == focused_offset:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#C4B5FD" penwidth=2]')
        elif node_id == target_offset:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#EDE9FE" penwidth=1.5]')
        else:
            dot.body.append(f'\t"{node_id}" [label="{label}"]')

    sorted_edges = sorted(list(edges), key=lambda x: (str(x[0]), str(x[1])), reverse=True)
    for whole_offset, part_offset in sorted_edges:
        dot.body.append(f'\t"{whole_offset}" -> "{part_offset}"')

    # Collect all real synsets displayed in the graph (excluding "OTHERS_" summary nodes)
    real_synsets = [n for n in all_nodes if not str(n).startswith("OTHERS_")]
    other_synsets = sorted([n for n in real_synsets if n != focused_offset], reverse=True)
    ordered_synsets = [focused_offset] + other_synsets

    # Build navigation metadata for Arrow Buttons (Parents = Up, Children = Down, Siblings = Left/Right)
    focused_entry = data_dict.get(focused_offset, {})
    raw_wholes = [h["Target"] for h in focused_entry.get("Hypernyms", [])]
    raw_parts = [m["Target"] for m in focused_entry.get("Hyponyms", [])]

    focused_wholes = [w for w in raw_wholes if w in all_nodes] + [w for w in raw_wholes if w not in all_nodes]
    focused_parts = [p for p in raw_parts if p in all_nodes] + [p for p in raw_parts if p not in all_nodes]

    # Co-parts (Left / Right) come from EVERY whole of the focused node, not only the first one.
    # Example: Eurasia is a part of both eastern_hemisphere and northern_hemisphere, so Left / Right
    # must also reach Laurasia and North_America (the other parts of northern_hemisphere).
    # Wholes already on screen are used first; if none is shown yet (layer limit), use all of them.
    shown_wholes = [w for w in focused_wholes if w in all_nodes]
    sibling_wholes = shown_wholes if shown_wholes else focused_wholes

    focused_co_parts = []
    seen_co_parts = set()
    for nav_whole in sibling_wholes:
        whole_entry = data_dict.get(nav_whole, {})
        for m in whole_entry.get("Hyponyms", []):
            co_part = m["Target"]
            if co_part not in seen_co_parts:
                seen_co_parts.add(co_part)
                focused_co_parts.append(co_part)

    output_filename = f"verb_hypernym_tree_{target_offset}"
    try:
        dot.render(output_filename, format="svg", view=False)
        output_path = os.path.abspath(output_filename + ".svg")

        print("NAV_START")
        print(f"ROOT|{target_offset}")
        print(f"FOCUSED|{focused_offset}")
        print(f"PARENTS|{','.join(focused_wholes)}")
        for w_off in focused_wholes:
            w_label = format_whole_menu_option(data_dict, w_off).replace("|", "/")
            print(f"PARENT_OPT|{w_off}|{w_label}")
        print(f"CHILDREN|{','.join(focused_parts)}")
        print(f"SIBLINGS|{','.join(focused_co_parts)}")
        print("NAV_END")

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
        for level, part_map in sorted(dropdown_options["ancestors"].items()):
            for off in sorted(list(part_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, part_map[off]).replace("|", "/")
                print(f"ANC|{level}|{off}|{display_text}")

        for level, part_map in sorted(dropdown_options["descendants"].items()):
            for off in sorted(list(part_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, part_map[off]).replace("|", "/")
                print(f"DESC|{level}|{off}|{display_text}")

        for (whole_level, depth_idx), part_map in sorted(dropdown_options["anc_depth"].items()):
            for off in sorted(list(part_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, part_map[off]).replace("|", "/")
                print(f"ANC_DEPTH|{whole_level}|{depth_idx}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")

        print(f"SUCCESS:{output_path}")
    except Exception as e:
        print(f"ERROR: Graphviz rendering failed. {e}")
        sys.exit(1)


# ==========================================
# SERVER MODE: load the JSON once, then answer many requests
# ==========================================
# Started by the C# app as:  python holonym_meronym_backend7.py --server <json_file>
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
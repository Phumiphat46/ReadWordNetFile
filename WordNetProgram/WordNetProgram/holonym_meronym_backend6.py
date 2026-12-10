import argparse
import base64
import difflib
import json
import graphviz
import os
import sys


def load_json_data(filename):
    if not os.path.exists(filename):
        print(f"ERROR: Could not find {filename}")
        return None
    with open(filename, 'r', encoding='utf-8') as f:
        return json.load(f)


# Retrieves a list of ALL matching synsets (with fuzzy typo fallback)
def find_target_synsets_with_fuzzy(data_dict, query, min_similarity=0.78):
    matches = []

    query_clean = " ".join(query.strip().split())
    query_underscore = query_clean.replace(" ", "_")

    query_lower = query_clean.lower()
    query_underscore_lower = query_underscore.lower()

    for entry in data_dict.values():
        # 1. Match by exact Offset
        if entry["Offset"] == query_clean:
            matches.append(entry)
            continue

        # 2. Match English words (checks both "hot dog" and "hot_dog" case-insensitively)
        eng_words_lower = [w.lower() for w in entry.get("Words", [])]
        if query_lower in eng_words_lower or query_underscore_lower in eng_words_lower:
            matches.append(entry)
            continue

        # 3. Match Thai words (checks both with space and with underscore)
        thai_words = entry.get("ThaiWords", [])
        if query_clean in thai_words or query_underscore in thai_words:
            matches.append(entry)
            continue

    if matches:
        return matches, query_clean

    # 4. Fuzzy fallback when user makes a minor spelling mistake
    if len(query_clean) < 2:
        return [], query_clean

    best_ratio = 0.0
    best_matched_word = None

    for entry in data_dict.values():
        for tw in entry.get("ThaiWords", []):
            tw_clean = tw.replace("_", " ")
            ratio = difflib.SequenceMatcher(None, query_clean, tw_clean).ratio()
            if ratio > best_ratio:
                best_ratio = ratio
                best_matched_word = tw_clean

        for ew in entry.get("Words", []):
            ew_clean = ew.replace("_", " ").lower()
            ratio = difflib.SequenceMatcher(None, query_lower, ew_clean).ratio()
            if ratio > best_ratio:
                best_ratio = ratio
                best_matched_word = ew.replace("_", " ")

    if best_ratio >= min_similarity and best_matched_word:
        best_lower = best_matched_word.lower()
        best_underscore = best_matched_word.replace(" ", "_")
        best_underscore_lower = best_underscore.lower()

        for entry in data_dict.values():
            eng_words_lower = [w.lower() for w in entry.get("Words", [])]
            thai_words = entry.get("ThaiWords", [])
            if (
                best_lower in eng_words_lower
                or best_underscore_lower in eng_words_lower
                or best_matched_word in thai_words
                or best_underscore in thai_words
            ):
                matches.append(entry)

        return matches, best_matched_word

    return [], query_clean


def find_target_synsets(data_dict, query):
    matches, _ = find_target_synsets_with_fuzzy(data_dict, query)
    return matches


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
            thai_display = ", ".join(thai_words)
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
        holo_ids = [h["Target"] for h in entry.get("HolonymsPart", [])]
        mero_ids = [m["Target"] for m in entry.get("MeronymsPart", [])]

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
        return f"{base_text}  [Whole: {', '.join(whole_names)}]"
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

    all_parts = entry.get("MeronymsPart", [])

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
            all_indirect_parts = part_entry.get("MeronymsPart", [])

            if max_indirect_parts is not None and len(all_indirect_parts) > max_indirect_parts:
                shown_indirect_parts = all_indirect_parts[:max_indirect_parts]
                hidden_indirect_count = len(all_indirect_parts) - max_indirect_parts
                if hidden_indirect_count > 0:
                    edges.add((part_offset, f"OTHERS_{part_offset}_{hidden_indirect_count}"))
            else:
                shown_indirect_parts = all_indirect_parts

            for indirect_part in shown_indirect_parts:
                edges.add((part_offset, indirect_part["Target"]))

    for whole_hyp in entry.get("HolonymsPart", []):
        whole_offset = whole_hyp["Target"]
        edges.add((whole_offset, target_offset))

        whole_entry = data_dict.get(whole_offset)
        if whole_entry:
            all_co_parts = whole_entry.get("MeronymsPart", [])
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
                for indirect_whole_hyp in whole_entry.get("HolonymsPart", []):
                    indirect_whole_offset = indirect_whole_hyp["Target"]
                    edges.add((indirect_whole_offset, whole_offset))

                    indirect_whole_entry = data_dict.get(indirect_whole_offset)
                    if indirect_whole_entry:
                        all_indirect_co_parts = indirect_whole_entry.get("MeronymsPart", [])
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

    meronyms = entry.get("MeronymsPart", [])

    if current_depth > max_depth:
        if len(meronyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(meronyms)}"))
        return

    depth_bucket = dropdown_options["anc_depth"].setdefault((whole_level, current_depth), {})
    for mero in meronyms:
        depth_bucket.setdefault(mero["Target"], set()).add(current_offset)

    selected_at_depth = set(depth_selected.get(str(current_depth), [])) if depth_selected else set()
    if selected_at_depth:
        shown_meros = [m for m in meronyms if m["Target"] in selected_at_depth]
        remaining = len(meronyms) - len(shown_meros)
        if remaining > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))
    else:
        shown_meros = meronyms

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

    meronyms = entry.get("MeronymsPart", [])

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

    holonyms = entry.get("HolonymsPart", [])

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
            all_co_parts = whole_entry.get("MeronymsPart", [])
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

    meronyms = entry.get("MeronymsPart", [])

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

    holonyms = entry.get("HolonymsPart", [])

    if current_depth > expand_level:
        if len(holonyms) > 0:
            edges.add((f"OTHERS_ANC_OF_{current_offset}_{len(holonyms)}", current_offset))
        return

    for whole_holo in holonyms:
        whole_offset = whole_holo["Target"]
        edges.add((whole_offset, current_offset))

        whole_entry = data_dict.get(whole_offset)
        if whole_entry:
            all_co_parts = whole_entry.get("MeronymsPart", [])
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
                    co_part_meros = co_part_entry.get("MeronymsPart", [])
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
            for whole_holo in entry.get("HolonymsPart", []):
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
        all_wholes = {h["Target"] for h in entry.get("HolonymsPart", [])}
        hidden_wholes = len(all_wholes - displayed_wholes.get(node_id, set()))
        if hidden_wholes > 0:
            final_edges.add((f"OTHERS_ANC_OF_{node_id}_{hidden_wholes}", node_id))

    for node_id in other_part_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_parts = {m["Target"] for m in entry.get("MeronymsPart", [])}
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
    sys.stdout.reconfigure(encoding='utf-8')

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

    raw_data = load_json_data(args.json)
    if not raw_data:
        sys.exit(1)

    data_dict = {item["Offset"]: item for item in raw_data}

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
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#86f8a6" penwidth=2]')
        elif node_id == target_offset:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#DDFCE6" penwidth=1.5]')
        else:
            dot.body.append(f'\t"{node_id}" [label="{label}"]')

    sorted_edges = sorted(list(edges), key=lambda x: (str(x[0]), str(x[1])), reverse=True)
    for whole_offset, part_offset in sorted_edges:
        dot.body.append(f'\t"{whole_offset}" -> "{part_offset}"')

    # Collect all real synsets displayed in the graph (excluding "OTHERS_" summary nodes)
    real_synsets = [n for n in all_nodes if not str(n).startswith("OTHERS_")]
    other_synsets = sorted([n for n in real_synsets if n != focused_offset], reverse=True)
    ordered_synsets = [focused_offset] + other_synsets

    # Build navigation metadata for Arrow Buttons (Wholes = Up, Parts = Down, Co-Parts = Left/Right)
    focused_entry = data_dict.get(focused_offset, {})
    raw_wholes = [h["Target"] for h in focused_entry.get("HolonymsPart", [])]
    raw_parts = [m["Target"] for m in focused_entry.get("MeronymsPart", [])]

    focused_wholes = [w for w in raw_wholes if w in all_nodes] + [w for w in raw_wholes if w not in all_nodes]
    focused_parts = [p for p in raw_parts if p in all_nodes] + [p for p in raw_parts if p not in all_nodes]

    focused_co_parts = []
    if focused_wholes:
        nav_whole = focused_wholes[0]
        whole_entry = data_dict.get(nav_whole, {})
        focused_co_parts = [m["Target"] for m in whole_entry.get("MeronymsPart", [])]

    output_filename = f"part_whole_tree_{target_offset}"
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


if __name__ == "__main__":
    main()
import base64
from collections import deque
import json
import graphviz
import os
import sys

def load_json_data(filename):
    if not os.path.exists(filename):
        print(f"Error: Could not find {filename}")
        return None
    with open(filename, 'r', encoding='utf-8') as f:
        return json.load(f)

# Retrieves a list of ALL matching synsets to handle polysemy
def find_target_synsets(data_dict, query):
    matches = []

    # Clean extra spaces and create underscore versions (e.g., "hot dog" -> "hot_dog")
    query_clean = " ".join(query.strip().split())
    query_underscore = query_clean.replace(" ", "_")

    query_lower = query_clean.lower()
    query_underscore_lower = query_underscore.lower()

    for entry in data_dict.values():
        # 1. Match by exact offset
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

    return matches

# Builds a multi-line string containing all Thai words, English word, and Source
def get_node_label(data_dict, offset):
    # Catch the special "Others" node
    if str(offset).startswith("OTHERS_"):
        count = offset.split("_")[-1]
        return f"Others (+{count} more)"

    # INSTANT O(1) LOOKUP
    entry = data_dict.get(offset)
    if entry:
        english_word = entry.get("Words", ["unknown"])[0]
        thai_words = entry.get("ThaiWords", [])
        source = entry.get("ThaiWordsSource", "")

        if thai_words:
            # Join all Thai words for this specific taxonomy view
            thai_display = ", ".join(thai_words)
            label = f"{offset}: {thai_display}\\n({english_word})"
            if source:
                label += f"\\n{source}"
            return label
        else:
            return f"{offset}: {english_word}"

    # Fallback if the offset is completely missing from the JSON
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

# Builds a pipe-delimited string with both button text and full details for C#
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

        # Format immediate parents (Hypernyms) and children (Hyponyms) with Thai words and links
        hyper_ids = [h["Target"] for h in entry.get("Hypernyms", [])]
        hypo_ids = [h["Target"] for h in entry.get("Hyponyms", [])]

        hyper_links = [format_synset_link(data_dict, h_id) for h_id in hyper_ids]
        hypo_links = [format_synset_link(data_dict, h_id) for h_id in hypo_ids]

        hyper_str = ", ".join(hyper_links) if hyper_links else "None"
        hypo_str = f"{len(hypo_links)} synset(s)" + (f" ({', '.join(hypo_links)})" if hypo_links else "")

        return f"{offset}|{btn_text}|{all_eng}|{thai_display}|{source}|{gloss}|{hyper_str}|{hypo_str}"
    return f"{offset}|{offset}: unknown|unknown|-|-|No details available|None|0"

# Formats a synset option for the C# multi-select dropdown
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

# Formats a parent option for the C# Up-arrow ContextMenuStrip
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

# Formats a depth/descendant/ancestor synset option with its parent name(s) so mixed branches stay clear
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
        return f"{base_text}  [Parent: {', '.join(parent_names)}]"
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

    hyponyms = entry.get("Hyponyms", [])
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

    for parent_hyp in entry.get("Hypernyms", []):
        parent_offset = parent_hyp["Target"]
        edges.add((parent_offset, current_offset))

        parent_entry = data_dict.get(parent_offset)
        if parent_entry:
            # Handle lateral branches (Siblings at depth 1, Uncles/Aunts at depth 2, Great-Uncles at depth 3)
            if current_depth in lateral_limits:
                sib_limit, child_limit = lateral_limits[current_depth]
                all_sibs = parent_entry.get("Hyponyms", [])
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
                        sib_children = sib_entry.get("Hyponyms", [])
                        if child_limit is not None and len(sib_children) > child_limit:
                            shown_children = sib_children[:child_limit]
                            rem_children = len(sib_children) - child_limit
                            if rem_children > 0:
                                edges.add((sib_offset, f"OTHERS_{sib_offset}_{rem_children}"))
                        else:
                            shown_children = sib_children

                        for ch_hyp in shown_children:
                            edges.add((sib_offset, ch_hyp["Target"]))

            # Continue climbing upward to the next ancestor level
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

    hyponyms = entry.get("Hyponyms", [])

    # When lateral expansion stops at max_depth, show an "Others (+N more)" clue if hidden children exist
    if current_depth > max_depth:
        if len(hyponyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(hyponyms)}"))
        return

    # Always record all available hyponyms at this depth so the C# Depth node picker is populated
    depth_bucket = dropdown_options["anc_depth"].setdefault((anc_level, current_depth), {})
    for hyp in hyponyms:
        depth_bucket.setdefault(hyp["Target"], set()).add(current_offset)

    # If user picked specific nodes for this depth, show only those; otherwise show all
    selected_at_depth = set(depth_selected.get(str(current_depth), [])) if depth_selected else set()
    if selected_at_depth:
        shown_hyps = [h for h in hyponyms if h["Target"] in selected_at_depth]
        remaining = len(hyponyms) - len(shown_hyps)
        if remaining > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{remaining}"))
    else:
        shown_hyps = hyponyms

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

    hyponyms = entry.get("Hyponyms", [])

    # When downward traversal stops at the descendant layer limit, show an "Others (+N more)" clue if hidden children exist
    if current_depth > max_depth:
        if len(hyponyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(hyponyms)}"))
        return

    # Always record all available hyponyms at this descendant level so the C# picker is populated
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
        # Auto-select and display all descendants by default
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

    hypernyms = entry.get("Hypernyms", [])

    # When upward traversal stops at the ancestor layer limit, show an "Others (+N more)" clue if hidden parents exist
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
            all_sibs = parent_entry.get("Hyponyms", [])
            actual_sibs = [h for h in all_sibs if h["Target"] != current_offset]

            # Always send all available siblings with their parent so the Other Children dropdown is grouped by parent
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

    hyponyms = entry.get("Hyponyms", [])

    # When downward traversal stops at expand_level, show "Others (+N more)" if hidden children exist
    if current_depth > expand_level:
        if len(hyponyms) > 0:
            edges.add((current_offset, f"OTHERS_DES_OF_{current_offset}_{len(hyponyms)}"))
        return

    # Keep dropdown options populated
    desc_bucket = dropdown_options["descendants"].setdefault(current_depth, {})
    for hyp in hyponyms:
        desc_bucket.setdefault(hyp["Target"], set()).add(current_offset)

    # Show up to `expand_level` children at this level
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

    hypernyms = entry.get("Hypernyms", [])

    # When upward traversal stops at expand_level, show "Others (+N more)" if hidden parents exist
    if current_depth > expand_level:
        if len(hypernyms) > 0:
            edges.add((f"OTHERS_ANC_OF_{current_offset}_{len(hypernyms)}", current_offset))
        return

    for parent_hyp in hypernyms:
        parent_offset = parent_hyp["Target"]
        edges.add((parent_offset, current_offset))

        parent_entry = data_dict.get(parent_offset)
        if parent_entry:
            all_sibs = parent_entry.get("Hyponyms", [])
            actual_sibs = [h for h in all_sibs if h["Target"] != current_offset]

            anc_bucket = dropdown_options["ancestors"].setdefault(current_depth, {})
            for sib_hyp in actual_sibs:
                anc_bucket.setdefault(sib_hyp["Target"], set()).add(parent_offset)

            # Show up to `expand_level` other children (siblings) of this ancestor
            displayed_sibs = actual_sibs[:expand_level]
            rem_sibs = len(actual_sibs) - len(displayed_sibs)
            if rem_sibs > 0:
                edges.add((parent_offset, f"OTHERS_{parent_offset}_{rem_sibs}"))

            for sib_hyp in displayed_sibs:
                sib_offset = sib_hyp["Target"]
                expand_snapshot["ancestors"].setdefault(current_depth, set()).add(sib_offset)
                edges.add((parent_offset, sib_offset))

                # Show "Others (+N more)" clue if this sibling has hidden children
                sib_entry = data_dict.get(sib_offset)
                if sib_entry:
                    sib_hyps = sib_entry.get("Hyponyms", [])
                    if len(sib_hyps) > 0:
                        edges.add((sib_offset, f"OTHERS_DES_OF_{sib_offset}_{len(sib_hyps)}"))

            traverse_upward_expand(
                data_dict, parent_offset, edges, current_depth + 1, expand_level, visited_up, dropdown_options, expand_snapshot
            )


def build_family_tree_edges_new_filter(data_dict, target_offset, edges, config, dropdown_options, expand_snapshot):
    if not data_dict.get(target_offset):
        return

    # Basic Filter (Expand: N) mode
    if config.get("mode") == "expand":
        expand_level = config.get("expand", 0)
        if expand_level is None or expand_level < 0:
            expand_level = 0

        expand_snapshot["active"] = True
        expand_snapshot["expand_level"] = expand_level

        traverse_downward_expand(data_dict, target_offset, edges, 1, expand_level, set(), dropdown_options, expand_snapshot)
        traverse_upward_expand(data_dict, target_offset, edges, 1, expand_level, set(), dropdown_options, expand_snapshot)
        return

    # Advance Filter mode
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
# DAG POST-PROCESSING (EDGE & "OTHERS" SYNC)
# ==========================================
def reconcile_edges_and_others(data_dict, target_offset, edges, connect_visible_nodes=True):
    real_edges = set()
    other_anc_nodes = set()  # nodes that had an OTHERS_ANC_OF_* placeholder
    other_des_nodes = set()  # nodes that had an OTHERS_* / OTHERS_DES_OF_* child placeholder

    for u, v in edges:
        if str(u).startswith("OTHERS_ANC_OF_"):
            other_anc_nodes.add(v)
        elif str(v).startswith("OTHERS_"):
            other_des_nodes.add(u)
        else:
            real_edges.add((u, v))

    # Collect all real synset nodes currently in the graph
    real_nodes = {target_offset}
    for u, v in real_edges:
        real_nodes.add(u)
        real_nodes.add(v)

    # 1. Connect parent -> child whenever both nodes are already displayed (fixes asymmetric DAG paths)
    if connect_visible_nodes:
        for node_id in real_nodes:
            entry = data_dict.get(node_id)
            if not entry:
                continue
            for parent_hyp in entry.get("Hypernyms", []):
                parent_id = parent_hyp["Target"]
                if parent_id in real_nodes:
                    real_edges.add((parent_id, node_id))

    # Build lookup sets of actually displayed parents/children per node
    displayed_parents = {}
    displayed_children = {}
    for u, v in real_edges:
        displayed_children.setdefault(u, set()).add(v)
        displayed_parents.setdefault(v, set()).add(u)

    final_edges = set(real_edges)

    # 2. Recompute ancestor "Others (+N more)" using only truly hidden parents
    for node_id in other_anc_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_parents = {h["Target"] for h in entry.get("Hypernyms", [])}
        hidden_parents = len(all_parents - displayed_parents.get(node_id, set()))
        if hidden_parents > 0:
            final_edges.add((f"OTHERS_ANC_OF_{node_id}_{hidden_parents}", node_id))

    # 3. Recompute descendant "Others (+N more)" using only truly hidden children
    for node_id in other_des_nodes:
        entry = data_dict.get(node_id)
        if not entry:
            continue
        all_children = {h["Target"] for h in entry.get("Hyponyms", [])}
        hidden_children = len(all_children - displayed_children.get(node_id, set()))
        if hidden_children > 0:
            final_edges.add((node_id, f"OTHERS_DES_OF_{node_id}_{hidden_children}"))

    return final_edges


# ==========================================
# PROOF PATH HIGHLIGHTING HELPER
# ==========================================
def get_proof_path_edges(edges, ancestor_offset, descendant_offset):
    """
    Returns all edges (u, v) that lie on a directed path from ancestor_offset
    down to descendant_offset in the currently displayed graph.
    """
    if ancestor_offset == descendant_offset:
        return set()

    forward_adj = {}
    reverse_adj = {}
    for u, v in edges:
        if str(u).startswith("OTHERS_") or str(v).startswith("OTHERS_"):
            continue
        forward_adj.setdefault(u, set()).add(v)
        reverse_adj.setdefault(v, set()).add(u)

    # 1. All nodes reachable going DOWN from ancestor_offset (Word 2 / Goal Y)
    reachable_from_anc = set()
    stack = [ancestor_offset]
    while stack:
        curr = stack.pop()
        if curr in reachable_from_anc:
            continue
        reachable_from_anc.add(curr)
        stack.extend(forward_adj.get(curr, ()))

    # If descendant_offset (Word 1 / Start X) isn't reachable, there is no upward proof path
    if descendant_offset not in reachable_from_anc:
        return set()

    # 2. All nodes that can reach descendant_offset going UP
    can_reach_desc = set()
    stack = [descendant_offset]
    while stack:
        curr = stack.pop()
        if curr in can_reach_desc:
            continue
        can_reach_desc.add(curr)
        stack.extend(reverse_adj.get(curr, ()))

    # 3. Edges whose endpoints are both in the intersection form the exact proof path
    path_nodes = reachable_from_anc & can_reach_desc
    return {(u, v) for (u, v) in edges if u in path_nodes and v in path_nodes}


# ==========================================
# AUTO MODE: SHORTEST PATH (BFS) HELPER
# ==========================================
def find_shortest_path_bfs(data_dict, start_offset, goal_offsets, direction="up"):
    """
    Finds the shortest path from start_offset to any offset in goal_offsets using BFS.
    direction: 'up' (Hypernyms), 'down' (Hyponyms), or 'both' (undirected).
    Returns a list of offsets [start_offset, ..., goal_offset] or None if unreachable.
    """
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

        neighbors = []
        if direction in ("up", "both"):
            neighbors.extend(h["Target"] for h in entry.get("Hypernyms", []))
        if direction in ("down", "both"):
            neighbors.extend(h["Target"] for h in entry.get("Hyponyms", []))

        for nxt in neighbors:
            if nxt not in visited and nxt in data_dict:
                new_path = path + [nxt]
                if nxt in goal_set:
                    return new_path
                visited.add(nxt)
                queue.append(new_path)

    return None


def parse_limit(arg):
    try:
        val = int(arg)
        # Interpret negative numbers as "unlimited" (None)
        return val if val >= 0 else None
    except ValueError:
        # Default to unlimited if parsing fails
        return None

def main():
    # Force standard output to UTF-8 to prevent Thai text encoding errors in C#
    sys.stdout.reconfigure(encoding='utf-8')

    if len(sys.argv) < 3:
        print("ERROR: Missing arguments.")
        sys.exit(1)

    json_filename = sys.argv[1]
    query = sys.argv[2]

    raw_data = load_json_data(json_filename)
    if not raw_data:
        print("ERROR: Could not load JSON data.")
        sys.exit(1)

    # CONVERT LIST TO DICTIONARY FOR INSTANT O(1) LOOKUPS
    data_dict = {item["Offset"]: item for item in raw_data}

    # === LIGHTWEIGHT ON-DEMAND DEPTH PICKER LOOKUP (NO GRAPHVIZ RENDER) ===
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

    # === LIGHTWEIGHT ON-DEMAND DESCENDANT PICKER LOOKUP (NO GRAPHVIZ RENDER) ===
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

        matches = find_target_synsets(data_dict, target_query)
        if not matches:
            print("DROPDOWN_OPTIONS_START")
            print("DROPDOWN_OPTIONS_END")
            sys.exit(0)

        exact = [s for s in matches if s["Offset"] == target_query]
        target_offset = exact[0]["Offset"] if len(exact) == 1 else matches[0]["Offset"]

        dummy_edges = set()
        dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}
        traverse_downward_new(data_dict, target_offset, dummy_edges, 1, descendant_layers, desc_cfg, set(), dropdown_options)

        print("DROPDOWN_OPTIONS_START")
        for level, child_map in sorted(dropdown_options["descendants"].items()):
            for off in sorted(list(child_map.keys()), reverse=True):
                display_text = format_depth_dropdown_option(data_dict, off, child_map[off]).replace("|", "/")
                print(f"DESC|{level}|{off}|{display_text}")
        print("DROPDOWN_OPTIONS_END")
        sys.exit(0)

    target_synsets = find_target_synsets(data_dict, query)
    if not target_synsets:
        print(f"ERROR: Could not find '{query}' in the dataset.")
        sys.exit(1)

    # === POLYSEMY CHECK ===
    if len(target_synsets) > 1:
        exact_match = [s for s in target_synsets if s["Offset"] == query]
        if len(exact_match) == 1:
            target_synset = exact_match[0]
        else:
            print("POLYSEMY_START")
            for s in target_synsets:
                offset = s["Offset"]
                words = ", ".join(s.get("Words", []))
                thai_words = ", ".join(s.get("ThaiWords", []))
                gloss = s.get("Gloss", "No gloss available").replace("\n", " ")
                print(f"{offset}|{words}|{thai_words}|{gloss}")
            print("POLYSEMY_END")
            sys.exit(0)
    else:
        target_synset = target_synsets[0]

    target_offset = target_synset["Offset"]
    focused_offset = target_offset
    goal_offsets = []
    auto_status = ""
    auto_path = []
    edges = set()
    dropdown_options = {"ancestors": {}, "descendants": {}, "anc_depth": {}}
    expand_snapshot = {"active": False, "expand_level": 0, "ancestors": {}, "descendants": {}}

    if len(sys.argv) >= 5 and sys.argv[3] == "--new-filter":
        try:
            config_json = base64.b64decode(sys.argv[4]).decode("utf-8")
            new_filter_config = json.loads(config_json)
        except Exception as e:
            print(f"ERROR: Invalid new-filter config. {e}")
            sys.exit(1)

        req_focused = new_filter_config.get("focused_offset")
        if req_focused and req_focused in data_dict:
            focused_offset = req_focused

        # Resolve Goal (Y) query into matching synset offsets
        goal_query = new_filter_config.get("goal_query", "").strip()
        if goal_query:
            goal_matches = find_target_synsets(data_dict, goal_query)
            goal_offsets = [m["Offset"] for m in goal_matches]

        if new_filter_config.get("mode") == "auto":
            if not goal_offsets:
                auto_status = "GOAL_NOT_FOUND"
                auto_path = [target_offset]
            else:
                # 1. Shortest path UPWARD (X is a Y)
                up_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="up")
                if up_path:
                    auto_status = "PROVED"
                    auto_path = up_path
                    focused_offset = up_path[-1]
                    for i in range(len(up_path) - 1):
                        edges.add((up_path[i + 1], up_path[i]))  # parent -> child
                else:
                    # 2. Shortest path DOWNWARD (Y is a subset of X)
                    down_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="down")
                    if down_path:
                        auto_status = "FALSE_SUBSET"
                        auto_path = down_path
                        focused_offset = down_path[-1]
                        for i in range(len(down_path) - 1):
                            edges.add((down_path[i], down_path[i + 1]))  # parent -> child
                    else:
                        # 3. Shortest path UNDIRECTED (different branch via shared ancestor)
                        both_path = find_shortest_path_bfs(data_dict, target_offset, goal_offsets, direction="both")
                        if both_path:
                            auto_status = "FALSE_BRANCH"
                            auto_path = both_path
                            focused_offset = both_path[-1]
                            for i in range(len(both_path) - 1):
                                u, v = both_path[i], both_path[i + 1]
                                u_parents = {h["Target"] for h in data_dict.get(u, {}).get("Hypernyms", [])}
                                if v in u_parents:
                                    edges.add((v, u))  # v is parent of u
                                else:
                                    edges.add((u, v))  # u is parent of v
                        else:
                            auto_status = "NOT_CONNECTED"
                            auto_path = [target_offset]

            # Expand outward around the shortest path using the Expand: N value
            expand_level = new_filter_config.get("expand", 0)
            if expand_level is None or expand_level < 0:
                expand_level = 0

            visited_down = set()
            visited_up = set()
            for path_node in auto_path:
                traverse_downward_expand(
                    data_dict, path_node, edges, 1, expand_level,
                    visited_down, dropdown_options, expand_snapshot
                )
                traverse_upward_expand(
                    data_dict, path_node, edges, 1, expand_level,
                    visited_up, dropdown_options, expand_snapshot
                )
        else:
            build_family_tree_edges_new_filter(data_dict, target_offset, edges, new_filter_config, dropdown_options, expand_snapshot)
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

    # Reconcile cross-branch DAG edges and recalculate "Others (+N more)" counts
    edges = reconcile_edges_and_others(data_dict, target_offset, edges, connect_visible_nodes=True)

    dot = graphviz.Digraph(name="Tree")
    dot.attr(ranksep='1.5', nodesep='0.35', splines='polyline', concentrate='true')
    dot.attr('node', shape='box', fontname='Tahoma', style='round,filled', fillcolor='#F9F9F9')
    dot.attr('edge', fontname='Tahoma', color='#555555')

    all_nodes = set()
    all_nodes.add(target_offset)
    for parent_offset, child_offset in edges:
        all_nodes.add(parent_offset)
        all_nodes.add(child_offset)

    # Fallback to target_offset if the previously focused node is no longer displayed
    if focused_offset not in all_nodes:
        focused_offset = target_offset

    # Highlight edges from Goal (Word 2) down to Start (Word 1) when proved
    proof_path_edges = set()
    if focused_offset in goal_offsets:
        proof_path_edges = get_proof_path_edges(edges, focused_offset, target_offset)

    is_proved = (focused_offset in goal_offsets) and (len(proof_path_edges) > 0 or focused_offset == target_offset)

    for node_id in sorted(list(all_nodes)):
        label = get_node_label(data_dict, node_id)
        if node_id == focused_offset and node_id in goal_offsets:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#C8E6C9" color="#00C853" penwidth=3]')
        elif is_proved and node_id == target_offset:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#FFCDD2" color="#E53935" penwidth=3]')
        elif node_id == focused_offset:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#FFE0B2" penwidth=2]')
        elif node_id in goal_offsets:
            dot.body.append(f'\t"{node_id}" [label="{label}" fillcolor="#C8E6C9" penwidth=2]')
        else:
            dot.body.append(f'\t"{node_id}" [label="{label}"]')

    false_path_edges = set()
    if auto_status in ("FALSE_SUBSET", "FALSE_BRANCH") and len(auto_path) > 1:
        for i in range(len(auto_path) - 1):
            u, v = auto_path[i], auto_path[i + 1]
            if (u, v) in edges:
                false_path_edges.add((u, v))
            elif (v, u) in edges:
                false_path_edges.add((v, u))

    sorted_edges = sorted(list(edges), key=lambda x: (str(x[0]), str(x[1])), reverse=True)

    for parent_offset, child_offset in sorted_edges:
        if (parent_offset, child_offset) in proof_path_edges:
            dot.body.append(f'\t"{parent_offset}" -> "{child_offset}" [color="#00C853" penwidth=3.5]')
        elif (parent_offset, child_offset) in false_path_edges:
            dot.body.append(f'\t"{parent_offset}" -> "{child_offset}" [color="#E53935" penwidth=3 style="dashed"]')
        else:
            dot.body.append(f'\t"{parent_offset}" -> "{child_offset}"')

    # Collect all real synsets displayed in the graph (excluding "OTHERS_" summary nodes)
    real_synsets = [n for n in all_nodes if not str(n).startswith("OTHERS_")]
    other_synsets = sorted([n for n in real_synsets if n != focused_offset], reverse=True)
    ordered_synsets = [focused_offset] + other_synsets

    # Gather navigation neighbors for the focused node (prioritizing currently visible nodes)
    focused_entry = data_dict.get(focused_offset, {})
    raw_parents = [h["Target"] for h in focused_entry.get("Hypernyms", [])]
    raw_children = [h["Target"] for h in focused_entry.get("Hyponyms", [])]

    focused_parents = [p for p in raw_parents if p in all_nodes] + [p for p in raw_parents if p not in all_nodes]
    focused_children = [c for c in raw_children if c in all_nodes] + [c for c in raw_children if c not in all_nodes]

    focused_siblings = []
    if focused_parents:
        nav_parent = focused_parents[0]
        parent_entry = data_dict.get(nav_parent, {})
        focused_siblings = [h["Target"] for h in parent_entry.get("Hyponyms", [])]

    output_filename = f"hypernym_tree_{target_offset}"
    try:
        dot.render(output_filename, format="svg", view=False)
        output_path = os.path.abspath(output_filename + ".svg")

        print("NAV_START")
        print(f"ROOT|{target_offset}")
        print(f"FOCUSED|{focused_offset}")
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

if __name__ == "__main__":
    main()
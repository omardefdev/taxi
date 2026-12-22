#!/usr/bin/env python3
"""Mechanical checker of the specification under docs/.

Usage, from any folder:  python tools/spec_check.py

Prints one line per check (PASS or FAIL) with details, and exits with 1 when any
check fails. The tables of PLAN-01 sections 3.1, 3.2 and 4 are the source of truth.
The state names, the transitions and the compliance rows are compared with BUILD-PLAN.
Standard library only, Python 3.8 or later.
"""

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
SPEC = DOCS / "spec"
CLIENT = DOCS / "client"
PLAN01 = DOCS / "plans" / "PLAN-01-spec-and-parity-matrix.md"
BUILD_PLAN = DOCS / "reference" / "BUILD-PLAN.md"

MODULES = ["Identity", "Catalog", "Trips", "Dispatch", "Tracking", "Payments",
           "Messaging", "Support", "Admin"]
HEADER = ["ID", "Arabic name", "Release", "Surfaces", "Modules", "Plans",
          "Parity basis", "Status"]
SECTIONS = ["Summary", "Actors and preconditions", "Main flow",
            "Alternate and failure flows", "Business rules", "Data", "Interfaces",
            "Permissions", "Settings", "Acceptance criteria", "Out of scope",
            "Open questions"]
ROLES = {"SystemAdmin": "مدير النظام", "OperationsSupervisor": "مشرف العمليات",
         "Accountant": "المحاسب", "CustomerService": "خدمة الزبائن",
         "Auditor": "مدقق"}
MODES = {"Broadcast": "تعميم", "Sequential": "متتابع", "Manual": "يدوي"}
WAVES = {1: range(1, 46), 2: range(46, 60), 3: range(60, 75)}
GATES = {45, 59, 74}
MAX_DETAILS = 25

_cache = {}


def read(path):
    """Text of a file, or an empty string when it is missing or not UTF-8."""
    if path not in _cache:
        try:
            _cache[path] = path.read_text(encoding="utf-8")
        except (OSError, UnicodeDecodeError):
            _cache[path] = ""
    return _cache[path]


def rel(path):
    return path.relative_to(ROOT).as_posix()


def table_rows(text):
    """Cells of every table row, without separator rows."""
    rows = []
    for line in text.splitlines():
        line = line.strip()
        if not line.startswith("|"):
            continue
        cells = [c.strip() for c in re.split(r"(?<!\\)\|", line.strip("|"))]
        if all(re.fullmatch(r":?-+:?", c) or c == "" for c in cells):
            continue
        rows.append(cells)
    return rows


def section(text, start, end=None):
    """Text between a line that starts with `start` and one that matches `end`."""
    match = re.search(r"^" + start + r".*$", text, re.M)
    if not match:
        return ""
    rest = text[match.end():]
    stop = re.search(end or r"^## ", rest, re.M)
    return rest[:stop.start()] if stop else rest


def plan_numbers(cell):
    return [int(n) for n in re.findall(r"\d+", cell)]


def bare(cell):
    return cell.replace("`", "").replace("**", "").strip()


# --------------------------------------------------------------- definitions

def fixed_items():
    """F and C rows of PLAN-01: id -> dict(slug, release, surfaces, plans)."""
    text = read(PLAN01)
    items = {}
    for cells in table_rows(section(text, r"### 3\.1", r"^### ")):
        if re.fullmatch(r"F-\d\d", cells[0]):
            items[cells[0]] = {"slug": cells[1], "release": cells[3],
                               "surfaces": cells[4], "plans": plan_numbers(cells[5])}
    for cells in table_rows(section(text, r"### 3\.2", r"^## ")):
        if re.fullmatch(r"C-\d\d", cells[0]):
            items[cells[0]] = {"slug": cells[1], "release": cells[3],
                               "surfaces": None, "plans": plan_numbers(cells[4])}
    return items


ITEMS = fixed_items()


def spec_path(item):
    folder = "features" if item.startswith("F") else "capabilities"
    return SPEC / folder / "{}-{}.md".format(item, ITEMS[item]["slug"])


def spec_header(text):
    head = text.split("\n## ", 1)[0]
    return [(c[0], c[1]) for c in table_rows(head) if len(c) == 2 and c[0] != "Field"]


def spec_sections(text):
    parts = re.split(r"^## (.+)$", text, flags=re.M)
    return list(zip(parts[1::2], parts[2::2]))


AC_START = re.compile(
    r"\*\*([FC]-\d\d)/AC-(\d+)\*\*(?: \(([FC]-\d\d\.\d+)\))? — ")


def criteria(text):
    """List of (item, number, sub-capability, body)."""
    body = ""
    for title, content in spec_sections(text):
        if title.startswith("10."):
            body = content
    marks = list(AC_START.finditer(body))
    found = []
    for i, mark in enumerate(marks):
        end = marks[i + 1].start() if i + 1 < len(marks) else len(body)
        found.append((mark.group(1), int(mark.group(2)), mark.group(3),
                      body[mark.end():end]))
    return found


def headings(path, prefix, level="##"):
    """Identifiers defined by a heading, with the text under each."""
    text = read(path)
    pattern = r"^" + level + r" (" + prefix + r"-\d+) — (.+)$"
    marks = list(re.finditer(pattern, text, re.M))
    out = []
    for i, mark in enumerate(marks):
        end = marks[i + 1].start() if i + 1 < len(marks) else len(text)
        stop = re.search(r"^" + level + r" ", text[mark.end():end], re.M)
        body = text[mark.end():mark.end() + stop.start()] if stop else text[mark.end():end]
        out.append((mark.group(1), mark.group(2), body))
    return out


def first_cells(path, pattern):
    return [bare(c[0]) for c in table_rows(read(path)) if re.fullmatch(pattern, bare(c[0]))]


def non_functional():
    """N-id -> plan numbers."""
    out = {}
    for cells in table_rows(read(SPEC / "09-non-functional.md")):
        if re.fullmatch(r"N-\d\d", cells[0]):
            out[cells[0]] = [int(n) for n in re.findall(r"PLAN-(\d\d)", cells[-1])]
    return out


def definitions():
    return {
        "F": [i for i in ITEMS if i.startswith("F")],
        "C": [i for i in ITEMS if i.startswith("C")],
        "R": [h[0] for h in headings(SPEC / "10-compliance.md", "R")],
        "T": [h[0] for h in headings(SPEC / "05-trip-lifecycle.md", "T", "###")],
        "Q": [h[0] for h in headings(SPEC / "11-open-questions.md", "Q", "###")],
        "N": first_cells(SPEC / "09-non-functional.md", r"N-\d\d"),
        "S": first_cells(SPEC / "08-screens.md", r"S-[RDAPW]-\d\d"),
        "D": first_cells(DOCS / "DECISIONS.md", r"D-\d{3}"),
        "RL": first_cells(SPEC / "04-roles-permissions.md", r"RL-\d+"),
    }


def spec_files():
    return sorted(SPEC.rglob("*.md")) if SPEC.exists() else []


def written_files():
    """Documents that PLAN-01 and later plans write. The inputs are left out."""
    files = spec_files() + sorted(CLIENT.rglob("*.md"))
    files += [DOCS / "README.md", DOCS / "DECISIONS.md"]
    return [f for f in files if f.exists()]


# -------------------------------------------------------------------- checks

def k01():
    """Every deliverable of PLAN-01 section 4 exists"""
    errors, count = [], 0
    for cells in table_rows(section(read(PLAN01), r"## 4\. ")):
        for name in re.findall(r"`([^`]+)`", cells[0]):
            count += 1
            path = ROOT / name
            if name.endswith("/"):
                if not path.is_dir():
                    errors.append("missing folder " + name)
            elif not path.is_file():
                errors.append("missing " + name)
            elif path.stat().st_size == 0:
                errors.append("empty " + name)
    if not count:
        errors.append("no deliverables found in PLAN-01 section 4")
    return errors, "{} paths".format(count)


def k02():
    """35 feature files and 16 capability files with the fixed names"""
    errors, counts = [], []
    for folder, prefix, wanted in (("features", "F", 35), ("capabilities", "C", 16)):
        expected = {spec_path(i).name for i in ITEMS if i.startswith(prefix)}
        base = SPEC / folder
        actual = {p.name for p in base.iterdir()} if base.is_dir() else set()
        if len(expected) != wanted:
            errors.append("PLAN-01 lists {} {} items".format(len(expected), prefix))
        errors += ["missing {}/{}".format(folder, n) for n in sorted(expected - actual)]
        errors += ["unexpected {}/{}".format(folder, n) for n in sorted(actual - expected)]
        counts.append("{} in {}".format(len(actual), folder))
    return errors, ", ".join(counts)


def missing_specs(count):
    """A check over the specs must not pass because there is nothing to check."""
    return [] if count == 51 else ["checked {} specs, expected 51".format(count)]


def existing_specs():
    for item in sorted(ITEMS, key=lambda i: (i[0] != "F", i)):
        path = spec_path(item)
        if path.is_file():
            yield item, path, read(path)


def k03():
    """Header fields, twelve sections, module names, status"""
    errors, count = [], 0
    wanted = ["{}. {}".format(i + 1, s) for i, s in enumerate(SECTIONS)]
    for item, path, text in existing_specs():
        count += 1
        if not re.match(r"# " + item + r" — \S", text):
            errors.append("{}: title is not '# {} — name'".format(item, item))
        header = spec_header(text)
        if [k for k, _ in header] != HEADER:
            errors.append("{}: header fields are {}".format(item, [k for k, _ in header]))
        values = dict(header)
        errors += ["{}: empty header field {}".format(item, k) for k, v in header if not v]
        if values.get("ID") != item:
            errors.append("{}: ID is {}".format(item, values.get("ID")))
        if values.get("Status") != "Proposed":
            errors.append("{}: status is {}".format(item, values.get("Status")))
        for name in values.get("Modules", "").split(","):
            if name.strip() not in MODULES:
                errors.append("{}: unknown module '{}'".format(item, name.strip()))
        sections = spec_sections(text)
        if [t for t, _ in sections] != wanted:
            errors.append("{}: sections differ from the template".format(item))
        errors += ["{}: section '{}' is empty".format(item, t)
                   for t, body in sections if not body.strip()]
    errors += missing_specs(count)
    return errors, "{} specs".format(count)


def k04():
    """Release, surfaces and plans equal PLAN-01"""
    errors, count = [], 0
    for item, path, text in existing_specs():
        count += 1
        values, fixed = dict(spec_header(text)), ITEMS[item]
        if values.get("Release") != fixed["release"]:
            errors.append("{}: release {}".format(item, values.get("Release")))
        if fixed["surfaces"] and values.get("Surfaces") != fixed["surfaces"]:
            errors.append("{}: surfaces {}".format(item, values.get("Surfaces")))
        if not re.fullmatch(r"[RDAPW](, [RDAPW])*", values.get("Surfaces", "")):
            errors.append("{}: malformed surfaces".format(item))
        if plan_numbers(values.get("Plans", "")) != fixed["plans"]:
            errors.append("{}: plans {}".format(item, values.get("Plans")))
    errors += missing_specs(count)
    return errors, "{} specs".format(count)


def k05():
    """Acceptance criteria: unique, Given/When/Then, enough of them"""
    errors, seen, total = [], set(), 0
    for item, path, text in existing_specs():
        found = criteria(text)
        total += len(found)
        subs = sorted(set(re.findall(re.escape(item) + r"\.\d+", section(text, r"## 1\. "))))
        if len(found) < 4:
            errors.append("{}: {} criteria".format(item, len(found)))
        for owner, number, sub, body in found:
            name = "{}/AC-{}".format(owner, number)
            if owner != item:
                errors.append("{}: holds {}".format(item, name))
            if name in seen:
                errors.append("duplicate " + name)
            seen.add(name)
            low = body.lower()
            places = [re.search(r"\b" + w + r"\b", low) for w in ("given", "when", "then")]
            if not all(places):
                errors.append(name + ": Given, When or Then is missing")
            elif not places[0].start() < places[1].start() < places[2].start():
                errors.append(name + ": Given, When and Then are out of order")
            if subs and sub not in subs:
                errors.append(name + ": no sub-capability tag")
            if not subs and sub:
                errors.append(name + ": tag without a numbered summary")
        for sub in subs:
            count = sum(1 for f in found if f[2] == sub)
            if count < 3:
                errors.append("{}: {} criteria".format(sub, count))
        numbers = [f[1] for f in found]
        if numbers != list(range(1, len(numbers) + 1)):
            errors.append("{}: criteria are not numbered 1..n".format(item))
    errors += missing_specs(len(list(existing_specs())))
    return errors, "{} criteria".format(total)


def k06():
    """Every cited identifier resolves"""
    defined = {k: set(v) for k, v in definitions().items()}
    errors, count = [], 0
    for kind, names in definitions().items():
        for name in sorted({n for n in names if names.count(n) > 1}):
            errors.append("{} is defined twice".format(name))
    known_ac = set()
    rules = {}
    for item, path, text in existing_specs():
        known_ac |= {"{}/AC-{}".format(c[0], c[1]) for c in criteria(text)}
        rules[item] = set(re.findall(r"\*\*(BR-\d+)\*\*", text))
    token = re.compile(
        r"(?<![\w/-])(?:(?P<S>S-[RDAPW]-\d+)|(?P<RL>RL-\d+)|(?P<D>D-\d+)"
        r"|(?P<PLAN>PLAN-\d+)|(?P<X>[FCRNTQ]-\d+)(?P<AC>/(?:AC|BR)-\d+)?)(?![\w-])")
    for path in written_files():
        text = read(path)
        for m in token.finditer(text):
            count += 1
            name = m.group(0)
            if m.group("PLAN"):
                ok = 1 <= int(name[5:]) <= 74 and len(name) == 7
            elif m.group("S"):
                ok = name in defined["S"]
            elif m.group("RL"):
                ok = name in defined["RL"]
            elif m.group("D"):
                ok = name in defined["D"]
            else:
                base = m.group("X")
                ok = base in defined[base[0]]
                extra = m.group("AC")
                if ok and extra and extra.startswith("/AC"):
                    ok = name in known_ac
                elif ok and extra:
                    ok = extra[1:] in rules.get(base, set())
            if not ok:
                errors.append("{}: {} is not defined".format(rel(path), name))
    for item, path, text in existing_specs():
        for name in re.findall(r"(?<![\w/*-])BR-\d+", text):
            if name not in rules[item]:
                errors.append("{}: {} is not defined".format(item, name))
    return sorted(set(errors)), "{} citations".format(count)


def k07():
    """Release and wave agree"""
    errors, count = [], 0
    for item, path, text in existing_specs():
        count += 1
        values = dict(spec_header(text))
        release = values.get("Release", "")
        plans = plan_numbers(values.get("Plans", ""))
        if release not in ("1", "2", "3"):
            errors.append("{}: release '{}'".format(item, release))
        elif not any(p in WAVES[int(release)] for p in plans):
            errors.append("{}: release {} has no plan of its wave".format(item, release))
    errors += missing_specs(count)
    return errors, "{} specs".format(count)


def k08():
    """Every plan from 14 to 74 except the gates is cited"""
    cited = set()
    for item, path, text in existing_specs():
        cited |= set(plan_numbers(dict(spec_header(text)).get("Plans", "")))
    for plans in non_functional().values():
        cited |= set(plans)
    wanted = [p for p in range(14, 75) if p not in GATES]
    errors = ["PLAN-{:02d} is not cited".format(p) for p in wanted if p not in cited]
    return errors, "{} plans".format(len(wanted))


def k09():
    """The matrix agrees with the spec headers"""
    path = SPEC / "03-parity-matrix.md"
    errors, seen, releases = [], {"F": 0, "C": 0}, {"1": 0, "2": 0, "3": 0}
    for cells in table_rows(read(path)):
        item = bare(cells[0])
        if not re.fullmatch(r"[FC]-\d\d", item) or len(cells) != 10:
            continue
        seen[item[0]] += 1
        if item not in ITEMS or not spec_path(item).is_file():
            errors.append("{}: no spec".format(item))
            continue
        text = read(spec_path(item))
        values = dict(spec_header(text))
        title = text.splitlines()[0].split(" — ", 1)[-1]
        wanted = [item, values.get("Arabic name"), title, values.get("Release"),
                  values.get("Surfaces"), values.get("Modules"), values.get("Plans"),
                  None, str(len(criteria(text))), values.get("Status")]
        for i, value in enumerate(wanted):
            if value is not None and bare(cells[i]) != value:
                errors.append("{}: column {} is '{}', spec has '{}'".format(
                    item, i + 1, cells[i], value))
        if "({}/{})".format(spec_path(item).parent.name, spec_path(item).name) not in cells[7]:
            errors.append("{}: wrong link".format(item))
        if item[0] == "F" and cells[3] in releases:
            releases[cells[3]] += 1
    if (seen["F"], seen["C"]) != (35, 16):
        errors.append("{} feature rows and {} capability rows".format(seen["F"], seen["C"]))
    if tuple(releases.values()) != (17, 7, 11):
        errors.append("features per release: {}".format(tuple(releases.values())))
    return errors, "{} + {} rows, releases {}".format(
        seen["F"], seen["C"], "/".join(str(v) for v in releases.values()))


def k10():
    """R-01 to R-20 are traced to items and plans"""
    path = SPEC / "10-compliance.md"
    found = headings(path, "R")
    errors = []
    if [f[0] for f in found] != ["R-{:02d}".format(i) for i in range(1, 21)]:
        errors.append("requirements found: {}".format(len(found)))
    source = [c[0] for c in table_rows(section(read(BUILD_PLAN), r"## الأمان"))
              if len(c) == 2][1:]
    known = set(ITEMS) | set(first_cells(SPEC / "09-non-functional.md", r"N-\d\d"))
    for index, (name, _, body) in enumerate(found):
        met = re.search(r"\*\*Met by:\*\*(.*)", body)
        items = re.findall(r"\b[FCN]-\d\d\b", met.group(1)) if met else []
        if not items:
            errors.append(name + ": no items")
        errors += ["{}: {} does not exist".format(name, i) for i in items if i not in known]
        plans = re.search(r"\*\*Plans:\*\*(.*)", body)
        if not plans or not re.search(r"PLAN-\d\d", plans.group(1)):
            errors.append(name + ": no plan")
        if "to be confirmed with the authority" not in body.lower():
            errors.append(name + ": confirmation line is missing")
        if "**Evidence expected:**" not in body:
            errors.append(name + ": evidence is missing")
        if index < len(source) and source[index] not in body:
            errors.append(name + ": Arabic text differs from BUILD-PLAN")
    if len(source) != 20:
        errors.append("BUILD-PLAN has {} compliance rows".format(len(source)))
    return errors, "{} requirements".format(len(found))


def build_plan_transitions():
    rows = table_rows(section(read(BUILD_PLAN), r"## دورة حياة الرحلة"))
    return [(c[0], c[1]) for c in rows if len(c) == 4][1:]


def k11():
    """States, transitions, roles and dispatch modes"""
    errors = []
    transitions = build_plan_transitions()
    names = []
    for pair in transitions[:-1] + [("", transitions[-1][1])] if transitions else []:
        names += [n for n in pair if n and n not in names]
    if len(names) != 10 or len(transitions) != 9:
        errors.append("BUILD-PLAN gives {} states and {} transitions".format(
            len(names), len(transitions)))
    glossary = read(SPEC / "01-glossary.md")

    def terms(title):
        return {bare(c[0]): c[2] for c in table_rows(section(glossary, "## " + title))
                if len(c) == 4 and re.fullmatch(r"`[A-Za-z]+`", c[0]) and c[2]}

    states = terms("Trip states")
    if len(states) != 10:
        errors.append("the glossary has {} states".format(len(states)))
    errors += ["the glossary lacks the state " + n for n in names if n not in states.values()]
    for title, wanted in (("Roles", ROLES), ("Dispatch modes", MODES)):
        have = terms(title)
        if set(have) != set(wanted):
            errors.append("{} in the glossary: {}".format(title, sorted(have)))
        errors += ["{}: Arabic term is '{}'".format(k, have[k])
                   for k in wanted if k in have and wanted[k] not in have[k]]
    path = SPEC / "05-trip-lifecycle.md"
    table = {bare(c[0]): c[1] for c in table_rows(section(read(path), "## 1")) if len(c) > 1}
    for key, arabic in states.items():
        if table.get(key) != arabic:
            errors.append("the lifecycle does not define {} as {}".format(key, arabic))
    found = headings(path, "T", "###")
    if [f[0] for f in found] != ["T-{:02d}".format(i) for i in range(1, 10)]:
        errors.append("transitions found: {}".format([f[0] for f in found]))
    for (name, _, body), (source, target) in zip(found, transitions):
        if source not in body or target not in body:
            errors.append(name + ": from or to differs from BUILD-PLAN")
        for field in ("Trigger", "Actor", "Guard", "Effects", "Event"):
            if not re.search(r"\| " + field + r" \| \S", body):
                errors.append("{}: {} is missing".format(name, field))
    return errors, "{} states, {} transitions".format(len(states), len(found))


def k12():
    """Questions are complete, and the three deadlines exist"""
    found = headings(SPEC / "11-open-questions.md", "Q", "###")
    errors, owners, deadlines = [], {"Company": 0, "Team": 0, "Authority": 0}, set()
    if not found:
        errors.append("no questions")
    for name, _, body in found:
        def field(label):
            m = re.search(r"\*\*" + label + r":\*\* *(.+)", body)
            return m.group(1).strip() if m else ""
        owner = field("Owner")
        if owner not in owners:
            errors.append("{}: owner '{}'".format(name, owner))
        else:
            owners[owner] += 1
        plan = re.fullmatch(r"PLAN-(\d\d)", field("Needed before"))
        if not plan or not 1 <= int(plan.group(1)) <= 74:
            errors.append(name + ": no valid 'Needed before'")
        else:
            deadlines.add(int(plan.group(1)))
        for label in ("Question", "Why it matters", "Proposed default", "Status"):
            if not field(label):
                errors.append("{}: {} is missing".format(name, label))
    errors += ["no question has the deadline PLAN-{}".format(p)
               for p in (37, 42, 49) if p not in deadlines]
    return errors, "{} questions: {}".format(
        len(found), ", ".join("{} {}".format(v, k) for k, v in owners.items()))


KEYS = {
    "cfg": (r"cfg\.[a-z0-9_]+\.[a-z0-9_]+", "06-settings.md"),
    "perm": (r"perm\.[a-z0-9_]+\.[a-z0-9_]+\.[a-z0-9_]+", "04-roles-permissions.md"),
    "ntf": (r"ntf\.[a-z0-9_]+", "07-notifications.md"),
}


def k13():
    """Every cited setting, permission and notification is defined"""
    errors, info = [], []
    for kind, (pattern, name) in KEYS.items():
        defined = first_cells(SPEC / name, pattern)
        errors += ["{} is defined twice".format(k)
                   for k in sorted({d for d in defined if defined.count(d) > 1})]
        for path in written_files():
            for key in sorted(set(re.findall(r"\b" + pattern, read(path))) - set(defined)):
                errors.append("{}: {} is not defined".format(rel(path), key))
        if kind == "perm":
            errors += ["{}: unknown module".format(k) for k in defined
                       if k.split(".")[1] not in [m.lower() for m in MODULES]]
        info.append("{} {}".format(len(set(defined)), kind))
    return errors, ", ".join(info)


def k14():
    """No placeholder text, no broken link, valid UTF-8 without a mark"""
    errors, links = [], 0
    for path in written_files():
        text = read(path)
        for word in (r"\bTODO\b", r"\bTBD\b", r"\bFIXME\b", r"\?\?\?", r"(?i)\blorem\b"):
            if re.search(word, text):
                errors.append("{}: placeholder text".format(rel(path)))
    reports = sorted((ROOT / "reports").rglob("*.md")) if (ROOT / "reports").is_dir() else []
    for path in written_files() + reports:
        text = re.sub(r"```.*?```", "", read(path), flags=re.S)
        for target in re.findall(r"\]\(([^)\s]+)\)", text):
            if re.match(r"[a-z]+:", target) or target.startswith("#"):
                continue
            links += 1
            if not (path.parent / target.split("#")[0]).exists():
                errors.append("{}: broken link {}".format(rel(path), target))
    count = 0
    for folder in ("docs", "tools", "reports"):
        base = ROOT / folder
        for path in sorted(base.rglob("*")) if base.is_dir() else []:
            if not path.is_file() or "__pycache__" in path.parts:
                continue
            count += 1
            data = path.read_bytes()
            if data.startswith(b"\xef\xbb\xbf"):
                errors.append("{}: byte-order mark".format(rel(path)))
            try:
                data.decode("utf-8")
            except UnicodeDecodeError:
                errors.append("{}: not UTF-8".format(rel(path)))
    return errors, "{} links, {} files".format(links, count)


def k15():
    """The Arabic feature list"""
    path = CLIENT / "feature-list.ar.md"
    text = read(path)
    if not text:
        return ["missing " + rel(path)], ""
    errors = []
    for item in (i for i in ITEMS if i.startswith("F")):
        count = len(re.findall(r"(?<![\w-])" + item + r"(?!\d)", text))
        if count != 1:
            errors.append("{} appears {} times".format(item, count))
    decisions = section(text, r"## .*قرارات مطلوبة من الشركة")
    if not decisions.strip():
        errors.append("the decisions section is missing")
    approval = section(text, r"## .*الاعتماد")
    errors += ["the approval block lacks " + w
               for w in ("الاسم", "المنصب", "التاريخ", "التوقيع") if w not in approval]
    company = [q for q, _, body in headings(SPEC / "11-open-questions.md", "Q", "###")
               if re.search(r"\*\*Owner:\*\* *Company", body)]
    errors += ["{} is not in the decisions".format(q) for q in company if q not in decisions]
    errors += ["{} is not a company question".format(q)
               for q in sorted(set(re.findall(r"Q-\d+", text))) if q not in company]
    for word in ("Ridy", "ريدي", "CodeCanyon", "الهيئة", "الناظمة", "ترخيص", "$",
                 "دولار", "أسبوع-مطوّر"):
        if word.lower() in text.lower():
            errors.append("forbidden term: " + word)
    return errors, "{} company decisions".format(len(company))


def k16():
    """The product name and effort words stay out of the specification"""
    errors = []
    allowed = {"00-overview.md", "03-parity-matrix.md"}
    for path in spec_files():
        if "ridy" in read(path).lower() and path.name not in allowed:
            errors.append("{}: product name".format(rel(path)))
    for path in spec_files() + sorted(CLIENT.rglob("*")):
        if path.is_file():
            for word in ("dev-week", "أسبوع-مطوّر", "man-day"):
                if word in read(path).lower():
                    errors.append("{}: {}".format(rel(path), word))
    return errors, "{} files".format(len(spec_files()))


CHECKS = [k01, k02, k03, k04, k05, k06, k07, k08, k09, k10, k11, k12, k13, k14, k15, k16]


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    failed = 0
    for check in CHECKS:
        name = "K-" + check.__name__[1:]
        try:
            errors, info = check()
        except Exception as error:  # a broken document must not hide other checks
            errors, info = ["{}: {}".format(type(error).__name__, error)], ""
        failed += bool(errors)
        title = check.__doc__.strip()
        print("{} {} {}{}".format(name, "FAIL" if errors else "PASS", title,
                                  " ({})".format(info) if info else ""))
        for line in errors[:MAX_DETAILS]:
            print("       - " + line)
        if len(errors) > MAX_DETAILS:
            print("       - and {} more".format(len(errors) - MAX_DETAILS))
    print("{} of {} checks passed".format(len(CHECKS) - failed, len(CHECKS)))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())

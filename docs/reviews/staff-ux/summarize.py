"""Validate independent council cells and calculate per-cell medians."""
import json
import pathlib
import statistics
import sys

root = pathlib.Path(__file__).parent
names = ["new-staff", "bookkeeper", "interaction"]
for stage in sys.argv[1:]:
    folder = root / stage
    reviews = [json.loads((folder / f"{name}.json").read_text(encoding="utf-8")) for name in names]
    for name, review in zip(names, reviews):
        assert len(review) == 108, (stage, name, len(review))
        assert {(r["workflow"], r["criterion"]) for r in review} == {(w, c) for w in "ABCDEFGHI" for c in range(1, 13)}
        for cell in review:
            score = cell["score"]
            assert score is None or 1 <= score <= 10
            assert cell["evidence"]
            if score is not None and score < 9:
                assert cell["obstacle"] and cell["improvement"], cell
    result = []
    lines = [f"# {stage.replace('-', ' ').capitalize()} median matrix", "", "Each cell is the median of applicable independent ratings. NT means at least one reviewer could not score the criterion. N/A reasons remain in the individual reports. No overall average is used.", "", "| Workflow | " + " | ".join(map(str, range(1, 13))) + " |", "| --- |" + " --- |" * 12]
    for workflow in "ABCDEFGHI":
        displayed = []
        for criterion in range(1, 13):
            cells = [next(c for c in review if c["workflow"] == workflow and c["criterion"] == criterion) for review in reviews]
            numeric = [c["score"] for c in cells if isinstance(c["score"], (int, float))]
            missing = any(c["score"] is None and "n/a" not in json.dumps(c).lower() and "not applicable" not in json.dumps(c).lower() for c in cells)
            median = statistics.median(numeric) if numeric else None
            result.append(dict(workflow=workflow, criterion=criterion, median=median, ratings=[c["score"] for c in cells], not_tested=missing))
            shown = str(median).removesuffix(".0") if median is not None else "N/A"
            displayed.append(shown + " / NT" if missing else shown)
        lines.append("| " + workflow + " | " + " | ".join(displayed) + " |")
    below = sum(c["median"] is not None and c["median"] < 9 for c in result)
    missing = sum(c["not_tested"] for c in result)
    lines += ["", f"Applicable medians below 9: {below}. Cells with an unscored reviewer: {missing}.", "", "This matrix cannot override a wrong-entry blocker or establish an untested scenario. Read the individual reports before deciding acceptance."]
    (folder / "medians.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    (folder / "medians.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"{stage}: {below} below 9, {missing} with missing assessments")

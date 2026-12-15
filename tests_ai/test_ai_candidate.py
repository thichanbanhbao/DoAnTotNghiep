"""Kiểm thử ai_candidate.py (AI cho ứng viên). Chạy: python -m pytest tests_ai/test_ai_candidate.py -q"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import ai_candidate as ac  # noqa: E402


def test_run_empty_cv_returns_error():
    assert ac.run({"cv": {"text": "  "}, "jobs": []}) == {"error": "empty_cv"}


def test_run_no_jobs_gives_empty_results():
    r = ac.run({"cv": {"text": "Python developer"}, "jobs": []})
    assert r["results"] == []
    assert any("Python" in s for s in r["cv_skills"])


def test_analyze_mode_has_roadmap_and_tips():
    r = ac.run({"mode": "analyze", "cv": {"text": "C# developer 2 năm kinh nghiệm"},
                "jobs": [{"id": 1, "title": "x", "text": "C#, Docker, Redis"}]})
    it = r["results"][0]
    assert 5 <= it["score"] <= 99
    assert "Docker" in it["missing_skills"]
    assert any(x["skill"] == "Docker" for x in it["roadmap"])
    assert it["cv_tips"]


def test_rank_mode_is_lightweight_and_sorted():
    r = ac.run({"mode": "rank", "cv": {"text": "C# ASP.NET Core SQL Server"},
                "jobs": [{"id": 1, "title": "a", "text": "Flutter Dart"},
                         {"id": 2, "title": "b", "text": "C# ASP.NET Core SQL Server"}]})
    assert "roadmap" not in r["results"][0]
    assert r["results"][0]["id"] == 2
    assert r["results"][0]["score"] >= r["results"][1]["score"]


def test_roadmap_limits_to_8_and_priorities():
    rm = ac.build_roadmap([f"Skill{i}" for i in range(12)])
    assert len(rm) == 8
    assert rm[0]["priority"] == "Cao" and rm[7]["priority"] == "Thấp"


def test_roadmap_empty_missing():
    assert ac.build_roadmap([]) == []


def test_resource_groups():
    assert ac._resource_for("Docker")[0] == "DevOps/Cloud"
    assert ac._resource_for("Kỹ năng lạ xyz")[0] == "Kỹ năng chuyên môn"


def test_tips_flag_missing_metrics_and_keywords():
    tips = ac.build_cv_tips("Làm việc tại công ty", ["Docker"], "Docker")
    types = {t["type"] for t in tips}
    assert {"keyword", "metrics"} <= types


def test_tips_no_metrics_flag_when_quantified():
    cv = "Tối ưu truy vấn giảm 40% thời gian, phục vụ 5000 người dùng, hoàn thành 3 dự án"
    types = {t["type"] for t in ac.build_cv_tips(cv, [], "")}
    assert "metrics" not in types


def test_load_cv_text_missing_pdf_is_empty():
    assert ac._load_cv_text({"pdf": "does/not/exist.pdf"}) == ""

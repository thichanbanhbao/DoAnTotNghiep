"""Kiểm thử module AI trích xuất thông tin CV (cv_matcher.py).
Chạy:  python -m pytest tests_ai -q   (hoặc: python tests_ai/test_cv_extraction.py)
"""
import os
import sys
from datetime import datetime

import pytest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import cv_matcher as cm  # noqa: E402


# ---------- extract_skills_from_text ----------
def test_skills_empty_text():
    assert cm.extract_skills_from_text("") == set()
    assert cm.extract_skills_from_text(None) == set()


def test_skills_detects_python():
    assert any("python" in s.lower() for s in cm.extract_skills_from_text("Thành thạo Python và SQL"))


def test_skills_case_insensitive():
    assert cm.extract_skills_from_text("PYTHON") == cm.extract_skills_from_text("python")


def test_skills_returns_set():
    assert isinstance(cm.extract_skills_from_text("java, docker"), set)


def test_skills_negation_removed():
    with_neg = cm.extract_skills_from_text("Tôi chưa biết Docker")
    assert not any("docker" in s.lower() for s in with_neg)


def test_skills_positive_docker():
    assert any("docker" in s.lower() for s in cm.extract_skills_from_text("Kinh nghiệm Docker, Kubernetes"))


def test_skills_unrelated_text_none():
    assert cm.extract_skills_from_text("hôm nay trời đẹp") == set()


def test_skills_separators_handled():
    s = cm.extract_skills_from_text("python;java\ndocker")
    assert len(s) >= 2


# ---------- extract_years_of_experience ----------
@pytest.mark.parametrize("text,expected", [
    ("3 năm kinh nghiệm", 3.0),
    ("2 years experience", 2.0),
    ("5+ years", 5.0),
    ("Kinh nghiệm 4 năm lập trình", 4.0),
])
def test_experience_direct(text, expected):
    assert cm.extract_years_of_experience(text) == expected


def test_experience_default_when_empty():
    assert cm.extract_years_of_experience("") == 1.0
    assert cm.extract_years_of_experience(None) == 1.0


def test_experience_default_when_no_info():
    assert cm.extract_years_of_experience("không có thông tin") == 1.0


def test_experience_year_range():
    assert cm.extract_years_of_experience("Công ty A: 2019 - 2022") == 3.0


def test_experience_year_range_present():
    y = cm.extract_years_of_experience("Công ty B: 2020 - present")
    assert y == min(25.0, datetime.now().year - 2020)


def test_experience_month_range():
    assert cm.extract_years_of_experience("03/2021 - 03/2023") == 2.0


def test_experience_capped():
    assert cm.extract_years_of_experience("2001 - 2020") <= 25.0


# ---------- extract_education_level ----------
@pytest.mark.parametrize("text,expected", [
    ("Tiến sĩ Khoa học máy tính", "Tiến sĩ"),
    ("PhD in AI", "Tiến sĩ"),
    ("Thạc sĩ CNTT", "Thạc sĩ"),
    ("MBA Harvard", "Thạc sĩ"),
    ("Cử nhân Công nghệ thông tin", "Đại học"),
    ("Bachelor of Science", "Đại học"),
    ("Cao đẳng nghề", "Cao đẳng"),
    ("Chứng chỉ AWS", "Chứng chỉ"),
    ("", "Khác"),
])
def test_education_levels(text, expected):
    assert cm.extract_education_level(text) == expected


def test_education_highest_wins():
    assert cm.extract_education_level("Đại học, sau đó Thạc sĩ") == "Thạc sĩ"


def test_education_default_university():
    assert cm.extract_education_level("không rõ") == "Đại học"


# ---------- preprocess / pdf ----------
def test_preprocess_empty():
    assert cm.preprocess_text("") == ""


def test_preprocess_strips_symbols():
    out = cm.preprocess_text("Python!!! @@@ SQL")
    assert "@" not in out and "!" not in out


def test_pdf_missing_file_returns_empty():
    assert cm.extract_text_from_pdf("khong_ton_tai.pdf") == ""


if __name__ == "__main__":
    sys.exit(pytest.main([__file__, "-q"]))

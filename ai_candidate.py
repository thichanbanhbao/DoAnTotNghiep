"""
AI DÀNH CHO ỨNG VIÊN — JobMarket
Tái sử dụng cv_matcher.py (chỉ import, không sửa hành vi hàm cũ).

Dùng: python ai_candidate.py <input.json>
Input : {"mode": "analyze"|"rank", "cv": {"text": "...", "pdf": "path?"},
         "jobs": [{"id": 1, "title": "...", "text": "..."}]}
Output: {"results": [...]}  (JSON ASCII-safe trên stdout)
"""
import json
import os
import re
import sys

import cv_matcher as cm

# ------------------------------------------------------------------------------
# Kho tài liệu học gợi ý (mô tả, không phải link cứng) theo nhóm kỹ năng
# ------------------------------------------------------------------------------
_RESOURCES = [
    (("react", "vue", "angular", "next", "javascript", "typescript", "html", "css", "tailwind", "bootstrap", "redux"),
     "Frontend", "Làm 2-3 dự án giao diện nhỏ (landing page, todo app, dashboard) và đưa lên GitHub Pages.",
     ["Tài liệu chính thức trên MDN Web Docs / react.dev / vuejs.org", "Khóa 'The Odin Project' hoặc 'Frontend Masters' (miễn phí/trả phí)", "Thực hành trên Frontend Mentor"]),
    (("c#", ".net", "asp.net", "entity framework"),
     ".NET", "Xây một ứng dụng web CRUD có đăng nhập, phân quyền, EF Core và triển khai thử.",
     ["Microsoft Learn: lộ trình C# và ASP.NET Core", "Khóa 'ASP.NET Core MVC' trên Udemy/YouTube (Tedu, Kteam)", "Tài liệu docs.microsoft.com/aspnet/core"]),
    (("java", "spring", "hibernate"),
     "Java", "Xây REST API với Spring Boot + JPA, thêm unit test và Docker.",
     ["Spring Boot Reference & spring.io/guides", "Khóa 'Java Programming' của MOOC.fi (miễn phí)"]),
    (("python", "django", "flask", "fastapi"),
     "Python", "Viết một API nhỏ bằng FastAPI/Flask kết nối cơ sở dữ liệu kèm test.",
     ["Python.org Tutorial", "Khóa 'Automate the Boring Stuff' / CS50P (Harvard)"]),
    (("node", "express", "nest", "php", "laravel", "golang", "ruby", "restful", "graphql", "microservice", "api"),
     "Backend", "Xây API có xác thực JWT, phân trang, xử lý lỗi và tài liệu Swagger.",
     ["Roadmap.sh/backend để nắm lộ trình tổng thể", "Tài liệu chính thức của framework", "Sách 'Designing Web APIs'"]),
    (("sql", "mysql", "postgres", "mongo", "redis", "oracle", "elastic", "database"),
     "Cơ sở dữ liệu", "Thiết kế lược đồ cho 1 bài toán thật, viết truy vấn JOIN/GROUP BY và tối ưu bằng index.",
     ["SQLBolt, Mode SQL Tutorial (miễn phí)", "Khóa 'Database Systems' hoặc tài liệu chính thức của hệ quản trị"]),
    (("docker", "kubernetes", "aws", "azure", "gcp", "cloud", "ci/cd", "linux", "devops"),
     "DevOps/Cloud", "Đóng gói một ứng dụng bằng Docker và dựng pipeline CI/CD bằng GitHub Actions.",
     ["Docker Get Started", "AWS Cloud Practitioner / Azure Fundamentals (AZ-900) - chứng chỉ nhập môn", "Roadmap.sh/devops"]),
    (("machine learning", "deep learning", "nlp", "power bi", "data", "tensorflow", "pytorch"),
     "Dữ liệu/AI", "Thực hiện một dự án trên Kaggle và viết báo cáo kết quả ngắn.",
     ["Khóa 'Machine Learning' của Andrew Ng (Coursera)", "Kaggle Learn (miễn phí)", "Fast.ai Practical Deep Learning"]),
    (("test", "selenium", "cypress", "playwright", "postman", "jmeter", "qa"),
     "Kiểm thử", "Viết bộ test tự động cho một web demo và báo cáo coverage.",
     ["ISTQB Foundation (chứng chỉ)", "Tài liệu Playwright/Cypress", "Khóa 'Test Automation University' (miễn phí)"]),
    (("flutter", "android", "ios", "kotlin", "swift", "dart"),
     "Mobile", "Xuất bản một ứng dụng mini lên Store (hoặc build APK) có gọi API.",
     ["Flutter.dev codelabs / developer.android.com training", "Khóa Udemy tương ứng"]),
    (("git", "oop", "clean architecture", "agile", "scrum"),
     "Nền tảng kỹ thuật", "Áp dụng Git flow trong dự án nhóm và refactor theo nguyên tắc SOLID.",
     ["Pro Git (miễn phí)", "Sách 'Clean Code'", "Atlassian Git Tutorials"]),
]

_GENERIC = ("Kỹ năng chuyên môn", "Học qua dự án thực tế nhỏ và ghi lại kết quả vào CV.",
            ["Tìm khóa học nhập môn trên Coursera/Udemy/YouTube", "Đọc tài liệu chính thức của công cụ", "Làm 1 bài tập/dự án minh họa và đưa vào mục Dự án của CV"])


def _resource_for(skill):
    s = skill.lower()
    for keys, group, plan, res in _RESOURCES:
        if any(k in s for k in keys):
            return group, plan, res
    return _GENERIC


def build_roadmap(missing, weeks_per_skill=2):
    items = []
    for i, skill in enumerate(missing[:8]):
        group, plan, res = _resource_for(skill)
        items.append({
            "skill": skill,
            "group": group,
            "priority": "Cao" if i < 3 else ("Trung bình" if i < 6 else "Thấp"),
            "estimate": f"{weeks_per_skill} tuần",
            "plan": plan,
            "resources": res,
        })
    return items


# ------------------------------------------------------------------------------
# Gợi ý chỉnh sửa CV
# ------------------------------------------------------------------------------
_NUM_RE = re.compile(r'\d+\s*(%|\+|k\b|tr\b|triệu|users?|người dùng|khách hàng|dự án|project|ms\b|giây|tháng|năm)', re.I)
_SECTIONS = {
    "Mục tiêu nghề nghiệp": ("mục tiêu", "objective", "summary", "giới thiệu"),
    "Kinh nghiệm làm việc": ("kinh nghiệm", "experience", "work history"),
    "Học vấn": ("học vấn", "education", "đại học", "trường"),
    "Kỹ năng": ("kỹ năng", "skills"),
    "Dự án": ("dự án", "project"),
    "Chứng chỉ": ("chứng chỉ", "certificate", "toeic", "ielts"),
}
_ACTION_VERBS = ("phát triển", "xây dựng", "triển khai", "tối ưu", "quản lý", "thiết kế", "dẫn dắt", "tăng", "giảm",
                 "developed", "built", "led", "optimized", "implemented", "designed")


def build_cv_tips(cv_text, missing, jd_text):
    if cm.is_placeholder_or_empty_cv(cv_text):
        return [{
            "type": "empty_template",
            "severity": "high",
            "title": "CV chưa được điền nội dung thực tế (0%)",
            "detail": "CV hiện chỉ chứa khung mẫu giữ chỗ mặc định (Tên trường học, Tên công ty, Tên kỹ năng...) nên hệ thống loại bỏ toàn bộ chữ mẫu và chấm 0%. Hãy bấm 'Sửa CV' để điền kỹ năng, kinh nghiệm và học vấn thật trước khi phân tích."
        }]
    cv_clean = cm.clean_cv_boilerplate(cv_text)
    tips = []
    t = (cv_clean or "").lower()
    if missing:
        tips.append({"type": "keyword", "severity": "high",
                     "title": "Thiếu từ khóa quan trọng của tin tuyển dụng",
                     "detail": "Bổ sung (nếu bạn thực sự có) các kỹ năng: " + ", ".join(missing[:8]) +
                               ". Đặt trong mục Kỹ năng và gắn với dự án cụ thể."})
    nums = len(_NUM_RE.findall(cv_clean or ""))
    if nums < 3:
        tips.append({"type": "metrics", "severity": "high",
                     "title": "Thiếu số liệu định lượng",
                     "detail": f"CV mới có {nums} số liệu. Hãy lượng hóa thành tựu, ví dụ: 'tối ưu truy vấn giảm 40% thời gian tải', "
                               "'phục vụ 5.000 người dùng', 'hoàn thành 3 dự án'."})
    missing_sections = [name for name, keys in _SECTIONS.items() if not any(k in t for k in keys)]
    if missing_sections:
        tips.append({"type": "section", "severity": "medium",
                     "title": "Thiếu mục thông tin thường gặp",
                     "detail": "Cân nhắc thêm: " + ", ".join(missing_sections) + "."})
    if not any(v in t for v in _ACTION_VERBS):
        tips.append({"type": "style", "severity": "medium",
                     "title": "Thiếu động từ hành động",
                     "detail": "Bắt đầu mô tả bằng động từ mạnh: 'Phát triển', 'Xây dựng', 'Tối ưu', 'Triển khai'..."})
    words = len(re.findall(r'\w+', cv_clean or ""))
    if words < 150:
        tips.append({"type": "length", "severity": "medium", "title": "CV khá ngắn",
                     "detail": f"CV chỉ khoảng {words} từ. Mô tả rõ hơn vai trò, công nghệ và kết quả của từng dự án."})
    elif words > 1200:
        tips.append({"type": "length", "severity": "low", "title": "CV khá dài",
                     "detail": "Nên gói gọn trong 1-2 trang, ưu tiên nội dung liên quan đến vị trí ứng tuyển."})
    jd_exp = cm.extract_years_of_experience(jd_text, default_years=0.0)
    cv_exp = cm.extract_years_of_experience(cv_clean, default_years=0.0)
    if jd_exp > cv_exp + 0.4 and jd_exp >= 0.5:
        tips.append({"type": "experience", "severity": "medium",
                     "title": "Kinh nghiệm thể hiện chưa đủ so với yêu cầu",
                     "detail": f"JD yêu cầu khoảng {jd_exp:g} năm, CV thể hiện ~{cv_exp:g} năm. Nêu rõ thời gian từng vị trí, dự án cá nhân/thực tập liên quan."})
    if not tips:
        tips.append({"type": "ok", "severity": "low", "title": "CV đã khá tốt",
                     "detail": "Hãy tinh chỉnh nhẹ theo từng tin để tăng độ phù hợp."})
    return tips


# ------------------------------------------------------------------------------
def _load_cv_text(cv):
    text = cv.get("text") or ""
    if text.strip():
        return text
    pdf = cv.get("pdf") or ""
    if pdf and os.path.exists(pdf):
        return cm.extract_text_from_pdf(pdf)
    return ""


def _score(job_text, cv_text, jd_skills):
    m = cm.calculate_ml_score(job_text, cv_text, jd_skills)
    return m


def run(data):
    mode = data.get("mode", "analyze")
    cv_text = _load_cv_text(data.get("cv") or {})
    jobs = data.get("jobs") or []
    if not cv_text.strip():
        return {"error": "empty_cv"}

    is_empty_tpl = cm.is_placeholder_or_empty_cv(cv_text)
    cv_clean = "" if is_empty_tpl else cm.clean_cv_boilerplate(cv_text)
    cv_skills = [] if is_empty_tpl else sorted(cm.extract_skills_from_text(cv_clean))
    results = []
    for j in jobs:
        job_text = j.get("text") or ""
        jd_skills = cm.extract_skills_from_text(job_text)
        m = _score(job_text, cv_text, jd_skills)
        coverage = 0.0 if is_empty_tpl else (round(len(m["matched_skills"]) / len(jd_skills) * 100, 1) if jd_skills else None)
        item = {
            "id": j.get("id"),
            "title": j.get("title", ""),
            "score": m["final_score"],
            "tier": m["tier"],
            "matched_skills": m["matched_skills"],
            "missing_skills": m["missing_skills"],
            "skill_coverage": coverage,
        }
        if mode == "analyze":
            item["details"] = m["feature_vector"]
            item["cv_skills"] = cv_skills
            item["jd_skills"] = sorted(jd_skills)
            item["roadmap"] = build_roadmap(m["missing_skills"])
            item["cv_tips"] = build_cv_tips(cv_text, m["missing_skills"], job_text)
            item["cv_exp_years"] = 0.0 if is_empty_tpl else cm.extract_years_of_experience(cv_clean, default_years=0.0)
            item["jd_exp_years"] = cm.extract_years_of_experience(job_text, default_years=0.0)
            item["cv_edu_level"] = "Chưa rõ" if is_empty_tpl else cm.extract_education_level(cv_clean, default_level="Chưa rõ")
            item["jd_edu_level"] = cm.extract_education_level(job_text, default_level="Chưa rõ")
        results.append(item)
    results.sort(key=lambda x: x["score"], reverse=True)
    return {"results": results, "cv_skills": cv_skills}


if __name__ == "__main__":
    try:
        with open(sys.argv[1], "r", encoding="utf-8-sig") as f:
            payload = json.load(f)
        print(json.dumps(run(payload), ensure_ascii=True))
    except Exception as ex:  # noqa
        print(json.dumps({"error": "internal"}))
        print(f"[ai_candidate] {ex}", file=sys.stderr)
        sys.exit(1)

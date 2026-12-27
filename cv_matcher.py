"""
================================================================================
HỆ THỐNG PHÂN TÍCH & SO KHỚP CV ĐA TIÊU CHÍ (CUSTOM MULTI-CRITERIA CV MATCHER)
Đề tài: Sàn giao dịch việc làm JobMarket
Tác giả: Võ Tuấn Việt - MSSV: 2224801030324
================================================================================
Pipeline hoạt động:
  1. Đọc text từ CV PDF   →  PyMuPDF (fitz)
  2. Chuẩn hoá văn bản    →  Underthesea (NLP tiếng Việt)
  3. Bóc tách kỹ năng     →  Bộ từ điển 320+ Skill Taxonomy đa ngành + Regex NER
  4. Bóc tách kinh nghiệm →  Regex 3 lớp (direct + year-range + MM/YYYY)
  5. Bóc tách học vấn     →  Keyword matching phân cấp
  6. Tính điểm so khớp    →  MÔ HÌNH HỌC MÁY (Random Forest, đọc từ .pkl)
  7. Phân loại ứng viên   →  Gradient Boosting Classifier (đọc từ .pkl)
  8. Sinh gợi ý nhận xét  →  Gemini AI (nếu có) hoặc Rule-based fallback
================================================================================
"""

import json
import sys
import re
import os
import pickle
from datetime import datetime

import fitz  # PyMuPDF
from dotenv import load_dotenv
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.metrics.pairwise import cosine_similarity
from underthesea import word_tokenize

from feature_extractor import MultiFeatureExtractor

sys.stdout.reconfigure(encoding='utf-8') if hasattr(sys.stdout, 'reconfigure') else None
sys.stderr.reconfigure(encoding='utf-8') if hasattr(sys.stderr, 'reconfigure') else None

# Load API Key
load_dotenv()
api_key = os.getenv("GEMINI_API_KEY")

genai_client = None
if api_key:
    try:
        import google.generativeai as genai
        genai.configure(api_key=api_key)
        generation_config = {
            "temperature": 0.3, "top_p": 0.95,
            "max_output_tokens": 2048, "response_mime_type": "text/plain"
        }
        for name in ["gemini-2.0-flash", "gemini-1.5-flash"]:
            try:
                genai_client = genai.GenerativeModel(model_name=name, generation_config=generation_config)
                break
            except Exception:
                continue
    except Exception as e:
        print(f"[WARN] Gemini Init Warning: {e}", file=sys.stderr)

# ==============================================================================
# 1. BỘ TỪ ĐIỂN TRI THỨC 320+ KỸ NĂNG ĐA NGÀNH (DOMAIN SKILL TAXONOMY & ONTOLOGY)
# ==============================================================================
_DEFAULT_SKILL_TAXONOMY = {
    "React": ["react", "reactjs", "react.js", "react native"],
    "Vue.js": ["vue", "vuejs", "vue.js", "vue 3", "vuex", "pinia", "nuxt", "nuxtjs"],
    "Angular": ["angular", "angularjs", "angular 2+"],
    "Next.js": ["next.js", "nextjs", "next js"],
    "JavaScript": ["javascript", "js", "ecmascript", "es6", "es7"],
    "TypeScript": ["typescript", "ts"],
    "HTML5": ["html", "html5", "semantic html"],
    "CSS3": ["css", "css3", "sass", "scss", "less"],
    "TailwindCSS": ["tailwind", "tailwindcss", "tailwind css"],
    "Bootstrap": ["bootstrap", "bootstrap 4", "bootstrap 5"],
    "Redux": ["redux", "redux toolkit", "rtk"],
    "C#": ["c#", "csharp", "c-sharp"],
    ".NET Core": [".net", "dotnet", ".net core", ".net 6", ".net 8", ".net 9"],
    "ASP.NET Core MVC": ["asp.net", "asp.net core", "asp.net core mvc"],
    "ASP.NET Web API": ["web api", "asp.net web api"],
    "Entity Framework Core": ["entity framework", "ef core", "entity framework core"],
    "Java": ["java", "spring", "spring boot", "spring mvc", "hibernate", "jpa"],
    "Python": ["python", "django", "fastapi", "flask", "pydantic"],
    "Node.js": ["node.js", "nodejs", "node js", "express", "expressjs", "nest.js", "nestjs"],
    "PHP": ["php", "laravel", "codeigniter", "symfony", "wordpress"],
    "Golang": ["go", "golang", "gin", "gorm", "fiber"],
    "C/C++": ["c++", "cpp", "c/c++"],
    "Ruby": ["ruby", "ruby on rails", "rails"],
    "SQL Server": ["sql server", "mssql", "t-sql", "tsql"],
    "MySQL": ["mysql", "mariadb"],
    "PostgreSQL": ["postgresql", "postgres"],
    "MongoDB": ["mongodb", "mongo", "nosql"],
    "Redis": ["redis", "in-memory cache"],
    "Oracle DB": ["oracle", "oracle db", "pl/sql"],
    "Elasticsearch": ["elasticsearch", "elastic search", "elk"],
    "Docker": ["docker", "dockerfile", "docker-compose"],
    "Kubernetes": ["kubernetes", "k8s"],
    "AWS": ["aws", "amazon web services", "ec2", "s3", "lambda", "rds"],
    "Microsoft Azure": ["azure", "microsoft azure", "azure devops"],
    "Google Cloud (GCP)": ["gcp", "google cloud"],
    "CI/CD": ["ci/cd", "cicd", "jenkins", "github actions", "gitlab ci"],
    "Linux / Ubuntu": ["linux", "ubuntu", "centos", "debian", "bash", "shell script"],
    "Git": ["git", "github", "gitlab", "bitbucket"],
    "RESTful API": ["restful api", "rest api", "rest", "web api"],
    "GraphQL": ["graphql"],
    "Microservices": ["microservices", "microservice", "kiến trúc microservice"],
    "OOP": ["oop", "lập trình hướng đối tượng", "object oriented"],
    "Clean Architecture": ["clean architecture", "onion architecture", "cqrs", "mediatr"],
    "Unit Testing": ["unit test", "unit testing", "nunit", "xunit", "junit", "jest", "mocha"],
    "Automation Testing": ["automation test", "selenium", "cypress", "playwright", "postman", "jmeter"],
    "Flutter": ["flutter", "dart"],
    "iOS Development": ["ios", "swift", "swiftui", "objective-c"],
    "Android Development": ["android", "kotlin"],
    "Machine Learning": ["machine learning", "ml", "học máy", "scikit-learn", "sklearn"],
    "Deep Learning": ["deep learning", "dl", "pytorch", "tensorflow", "keras"],
    "NLP": ["nlp", "xử lý ngôn ngữ tự nhiên", "natural language processing", "underthesea", "transformers", "bert", "gpt"],
    "Power BI": ["data analysis", "pandas", "numpy", "powerbi", "power bi", "tableau", "data visualization"],
}

def _load_skill_taxonomy():
    tax_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "skill_taxonomy_300.json")
    if os.path.exists(tax_path):
        try:
            with open(tax_path, "r", encoding="utf-8") as f:
                data = json.load(f)
                if "skills" in data and isinstance(data["skills"], dict):
                    return data["skills"]
        except Exception:
            pass
    return _DEFAULT_SKILL_TAXONOMY

SKILL_TAXONOMY = _load_skill_taxonomy()

_COMPILED_SKILL_PATTERNS = {
    std_skill: re.compile(
        r'(?:\b|\s|^)(?:' + '|'.join(re.escape(alias.lower()) for alias in aliases) + r')(?:\b|\s|$)'
    )
    for std_skill, aliases in SKILL_TAXONOMY.items()
}

# ==============================================================================
# 2. MODULE TRÍCH XUẤT VĂN BẢN (TEXT EXTRACTION)
# ==============================================================================
def extract_text_from_pdf(pdf_path):
    """Trích xuất toàn bộ text từ file PDF với PyMuPDF"""
    try:
        if not os.path.exists(pdf_path):
            return ""
        doc = fitz.open(pdf_path)
        return "\n".join(page.get_text() for page in doc)
    except Exception as e:
        print(f"[ERROR] PDF Extraction failed: {e}", file=sys.stderr)
        return ""

def preprocess_text(text):
    """Chuẩn hoá ký tự và tách từ tiếng Việt với Underthesea"""
    if not text:
        return ""
    text = text.lower()
    text = re.sub(
        r'[^a-zA-Z0-9\s\+\#\.\/àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]',
        ' ', text)
    return word_tokenize(text, format="text")


# Các cụm văn bản giữ chỗ (placeholder) mặc định trong khung mẫu CV chưa điền
_CV_PLACEHOLDER_PATTERNS = [
    r'vị trí ứng tuyển',
    r'dd/mm/yy(?:yy)?',
    r'0123\s*456\s*789',
    r'email@student\.tdmu\.edu\.vn',
    r'quận a,\s*thành phố hà nội',
    r'facebook\.com/cvprofile',
    r'nam\s*/\s*nữ',
    r'mục tiêu nghề nghiệp của bạn,?\s*bao gồm mục tiêu ngắn hạn và dài hạn',
    r'bắt đầu\s*-\s*kết thúc',
    r'tên trường học',
    r'ngành học\s*/\s*môn học',
    r'mô tả quá trình học tập hoặc thành tích của bạn',
    r'tên tổ chức',
    r'vị trí của bạn',
    r'mô tả hoạt động',
    r'tên công ty',
    r'vị trí công việc',
    r'mô tả kinh nghiệm làm việc của bạn',
    r'tên kỹ năng',
    r'kỹ năng mới',
    r'nhập nội dung tại đây',
]
_CV_SECTION_HEADERS = [
    r'\bmục tiêu nghề nghiệp\b',
    r'\bkinh nghiệm làm việc\b',
    r'\bhọc vấn\b',
    r'\bhoạt động\b',
    r'\bkỹ năng\b',
    r'\bdự án nổi bật\b',
    r'\bchứng chỉ\b',
    r'\bgiải thưởng\b',
    r'\bthông tin thêm\b',
]
_PLACEHOLDER_RE = re.compile('|'.join(_CV_PLACEHOLDER_PATTERNS), re.IGNORECASE)
_HEADERS_RE = re.compile('|'.join(_CV_SECTION_HEADERS), re.IGNORECASE)


def clean_cv_boilerplate(text):
    """Loại bỏ toàn bộ chữ giữ chỗ (placeholder) của mẫu CV trắng chưa điền nội dung."""
    if not text:
        return ""
    cleaned = _PLACEHOLDER_RE.sub(' ', text)
    # Nếu CV có chứa nhiều cụm placeholder (>= 3 cụm), loại bỏ luôn các tiêu đề mục trống
    if len(_PLACEHOLDER_RE.findall(text)) >= 3:
        cleaned = _HEADERS_RE.sub(' ', cleaned)
    return re.sub(r'\s+', ' ', cleaned).strip()


def is_placeholder_or_empty_cv(text):
    """Kiểm tra xem CV có phải là CV trống hoặc chỉ toàn chữ giữ chỗ mẫu hay không."""
    if not text or not text.strip():
        return True
    cleaned = clean_cv_boilerplate(text)
    # Loại bỏ các tiêu đề mục mặc định và từ 'test'/'cv' đơn lẻ để đếm số từ thực chất
    probe = _HEADERS_RE.sub(' ', cleaned)
    words = [w for w in re.findall(r'\w+', probe.lower()) if len(w) > 1 and w not in ('test', 'cv', 'demo', 'mẫu', 'untitled')]
    skills = extract_skills_from_text(cleaned)
    return len(words) < 6 and len(skills) == 0

# ==============================================================================
# 3. THUẬT TOÁN TRÍCH XUẤT THỰC THỂ TỰ XÂY DỰNG (CUSTOM NER / IE)
# ==============================================================================
_NEGATION_CLAUSE_REGEX = re.compile(
    r'(?:chưa biết|không biết|chưa làm|không làm|chưa dùng|chưa từng|chưa nắm được|chưa học|chưa có kiến thức|không thành thạo|no experience (?:in|with)|not familiar with|don\'t know|do not know|lack of experience (?:in|with)|haven\'t used|never used)[^.;\n]*',
    re.IGNORECASE
)

def extract_skills_from_text(text):
    """
    Trích xuất danh sách kỹ năng chuẩn hoá từ văn bản dựa trên 320+ Skill Taxonomy.
    Tự động loại bỏ các mệnh đề phủ định tiếng Việt và tiếng Anh
    (VD: 'chưa biết Docker', 'no experience in Docker', 'not familiar with Kubernetes')
    và sử dụng bộ Regex đã biên dịch sẵn (pre-compiled) giúp tốc độ xử lý cực nhanh.
    """
    if not text:
        return set()
    cleaned_text = _NEGATION_CLAUSE_REGEX.sub(' ', text.lower())
    text_lower = " " + re.sub(r'[\n\r\t,;()\[\]{}:]', ' ', cleaned_text) + " "
    found = set()
    for std_skill, pattern in _COMPILED_SKILL_PATTERNS.items():
        if pattern.search(text_lower):
            found.add(std_skill)
    return found

def extract_years_of_experience(text, default_years=0.0):
    """
    Bóc tách số năm kinh nghiệm — 3 lớp Regex:
      Lớp 1: Cụm từ trực tiếp   "3 năm kinh nghiệm", "2+ years"
      Lớp 2: Khoảng năm         "2020 - 2024", "2019 - present"
      Lớp 3: Khoảng tháng/năm  "03/2021 - 08/2024"
    Trả về default_years (mặc định 0.0) nếu văn bản không thể hiện năm kinh nghiệm nào.
    """
    if not text:
        return default_years
    t = clean_cv_boilerplate(text).lower()
    if not t:
        return default_years

    if any(k in t for k in ["không yêu cầu kinh nghiệm", "chưa có kinh nghiệm", "no experience required"]):
        return 0.0

    if any(k in t for k in ["dưới 1 năm", "duoi 1 nam", "under 1 year", "less than 1 year", "< 1 năm", "<1 năm"]):
        return 0.5

    # Lớp 1A — Khoảng năm kinh nghiệm (VD: "1 - 2 năm kinh nghiệm", "Kinh nghiệm: 5 - 7 năm", "từ 3 đến 5 năm")
    # Lấy trung vị khoảng (a + b) / 2 để phân biệt ứng viên mới chạm sàn (VD 1 năm / 1-2 năm = 66.7%; 5 năm / 5-7 năm = 83.3%) với ứng viên đạt trọn khung (100%)
    for rpat in [
        r'(\d+(?:[.,]\d+)?)\s*(?:-|–|—|đến|to)\s*(\d+(?:[.,]\d+)?)\s*(?:năm|nam|year|years|year\(s\))\s*(?:of\s+)?(?:kinh nghiệm|exp|experience|làm việc)',
        r'(?:kinh nghiệm|experience|yêu cầu kn|số năm kn)[:\s]*(?:từ\s*|khoảng\s*)?(\d+(?:[.,]\d+)?)\s*(?:-|–|—|đến|to)\s*(\d+(?:[.,]\d+)?)\s*(?:năm|nam|year|years|year\(s\))',
    ]:
        rm = re.search(rpat, t)
        if rm:
            try:
                low = float(rm.group(1).replace(',', '.'))
                high = float(rm.group(2).replace(',', '.'))
                if 0 < low <= high <= 30:
                    return round((low + high) / 2.0, 2)
            except ValueError:
                pass

    # Lớp 1B — Con số năm trực tiếp (VD: "3 năm kinh nghiệm", "trên 5 năm", "Kinh nghiệm: 2 năm", "3+ years")
    for pat in [
        r'(\d+(?:[.,]\d+)?)\s*\+?\s*(?:năm|nam|year|years|year\(s\))\s*(?:of\s+)?(?:kinh nghiệm|exp|experience)',
        r'(?:kinh nghiệm|experience|tối thiểu|ít nhất|trên|hơn|khoảng|từ|at least|over|minimum)[:\s]*(\d+(?:[.,]\d+)?)\s*\+?\s*(?:năm|nam|year|years|year\(s\))',
        r'(\d+(?:[.,]\d+)?)\s*\+\s*(?:năm|year|years)',
    ]:
        m = re.search(pat, t)
        if m:
            try:
                y = float(m.group(1).replace(',', '.'))
                if 0.5 <= y <= 30:
                    return y
            except ValueError:
                pass

    current_year = datetime.now().year

    # Lớp 2 — khoảng năm "YYYY - YYYY"
    year_ranges = re.findall(
        r'(20[0-2]\d)\s*(?:-|–|đến|to)\s*(20[0-2]\d|hiện tại|present|now)', t)
    total = sum(
        max(0, (current_year if e in ("hiện tại", "present", "now") else int(e)) - int(s))
        for s, e in year_ranges
    )
    if total > 0:
        return min(25.0, float(total))

    # Lớp 3 — khoảng tháng/năm "MM/YYYY - MM/YYYY"
    month_ranges = re.findall(
        r'(\d{1,2})[\/\-](20[0-2]\d)\s*(?:-|–|đến|to)\s*(?:(\d{1,2})[\/\-](20[0-2]\d)|(hiện tại|present|now))',
        t)
    total_months = 0
    for g in month_ranges:
        m_start, y_start = int(g[0]), int(g[1])
        if g[4]:
            m_end, y_end = datetime.now().month, current_year
        else:
            m_end, y_end = int(g[2]), int(g[3])
        total_months += max(0, (y_end - y_start) * 12 + (m_end - m_start))
    if total_months > 0:
        return min(25.0, round(total_months / 12, 1))

    return default_years

def extract_education_level(text, default_level="Chưa rõ"):
    """Bóc tách trình độ học vấn thực tế (trả về default_level='Chưa rõ' nếu không đề cập)."""
    if not text:
        return default_level
    t = clean_cv_boilerplate(text).lower()
    if not t:
        return default_level
    if any(k in t for k in ["tiến sĩ", "phd", "doctorate"]):
        return "Tiến sĩ"
    if any(k in t for k in ["thạc sĩ", "master", "mba", "m.sc", "m.s"]):
        return "Thạc sĩ"
    if any(k in t for k in ["đại học", "cử nhân", "kỹ sư", "học viện", "bachelor", "university", "b.s", "b.e", "b.sc", "tốt nghiệp đh"]):
        return "Đại học"
    if any(k in t for k in ["cao đẳng", "college", "associate"]):
        return "Cao đẳng"
    if any(k in t for k in ["trung cấp", "chứng chỉ", "certificate", "bootcamp"]):
        return "Chứng chỉ"
    return default_level

# ==============================================================================
# 4. LOAD MÔ HÌNH HỌC MÁY TỪ FILE .PKL
# ==============================================================================
_ML_MODEL = None

def _load_ml_model():
    """Load toàn bộ pipeline ML từ file .pkl (chỉ load 1 lần)"""
    global _ML_MODEL
    if _ML_MODEL is not None:
        return _ML_MODEL
    model_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "job_matcher_model.pkl")
    if not os.path.exists(model_path):
        print(f"[WARN] Model file not found: {model_path}. Run train_local_model.py first.", file=sys.stderr)
        return None
    try:
        with open(model_path, "rb") as f:
            _ML_MODEL = pickle.load(f)
        return _ML_MODEL
    except Exception as e:
        print(f"[ERROR] Cannot load ML model: {e}", file=sys.stderr)
        return None

# ==============================================================================
# 5. CHẤM ĐIỂM BẰNG MÔ HÌNH HỌC MÁY (ML SCORING ENGINE)
# ==============================================================================
def calculate_ml_score(job_text, cv_text, jd_skills):
    """
    Dùng Random Forest Regressor đã huấn luyện để dự đoán điểm so khớp.
    Nếu CV trống hoặc chỉ chứa chữ giữ chỗ mặc định của mẫu CV → trả thẳng 0.0%.
    """
    if is_placeholder_or_empty_cv(cv_text):
        return {
            "final_score":    0.0,
            "tier":           "Low",
            "matched_skills": [],
            "missing_skills": sorted(jd_skills),
            "feature_vector": {
                "Skill Ratio":     0.0,
                "Matched Count":   0.0,
                "Missing Count":   float(len(jd_skills)),
                "Exp Ratio":       0.0,
                "Edu Ratio":       0.0,
                "Semantic Cosine": 0.0,
            },
        }

    cv_clean  = clean_cv_boilerplate(cv_text)
    cv_skills = extract_skills_from_text(cv_clean)
    matched   = sorted(cv_skills & jd_skills)
    missing   = sorted(jd_skills - cv_skills)

    model = _load_ml_model()

    if model:
        extractor  = model["feature_extractor"]
        regressor  = model["regressor_model"]
        classifier = model["classifier_model"]

        feat = extractor.transform([(job_text, cv_clean)])
        raw_score = float(regressor.predict(feat)[0])

        # Kiểm soát bằng chứng thực tế: nếu khớp 0 kỹ năng, 0 năm KN và không nêu học vấn,
        # không để giá trị trung bình lá cây Random Forest đẩy điểm ảo lên 20-25%.
        exp_ratio_val = float(feat[0][3])
        edu_ratio_val = float(feat[0][4])
        sem_cos_val   = float(feat[0][5])
        if len(matched) == 0 and exp_ratio_val == 0.0 and edu_ratio_val == 0.0:
            raw_score = min(raw_score, round(sem_cos_val * 25.0, 1))

        final_score = round(min(99.0, max(0.0, raw_score)), 1)

        cls_tier = classifier.predict(feat)[0]
        if final_score >= 75:
            tier = "High"
        elif final_score >= 45:
            tier = "Medium"
        else:
            tier = "Low"

        feature_vector = {
            name: round(float(val), 4)
            for name, val in zip(model["feature_names"], feat[0])
        }
    else:
        cv_exp = extract_years_of_experience(cv_clean, default_years=0.0)
        jd_exp = extract_years_of_experience(job_text, default_years=0.0)

        skill_score = (len(matched) / len(jd_skills) * 100) if jd_skills else min(100, len(cv_skills) * 15)

        if jd_exp > 0:
            ratio = cv_exp / jd_exp
            exp_score = 100 if ratio >= 1.0 else round(ratio * 100, 1)
        else:
            exp_score = 100 if (cv_exp > 0 or len(cv_skills) > 0) else 0.0

        edu_rank = {"Tiến sĩ": 5, "Thạc sĩ": 4, "Đại học": 3, "Cao đẳng": 2, "Chứng chỉ": 1, "Khác": 1, "Chưa rõ": 0}
        cv_edu_r = edu_rank.get(extract_education_level(cv_clean, default_level="Chưa rõ"), 0)
        jd_edu_r = edu_rank.get(extract_education_level(job_text, default_level="Chưa rõ"), 0)
        if jd_edu_r > 0:
            edu_score = 100 if cv_edu_r >= jd_edu_r else round(cv_edu_r / jd_edu_r * 100, 1)
        else:
            edu_score = 100 if cv_edu_r > 0 else 0.0

        try:
            vec = TfidfVectorizer(ngram_range=(1, 2), sublinear_tf=True)
            mat = vec.fit_transform([preprocess_text(job_text), preprocess_text(cv_clean)])
            sem = float(cosine_similarity(mat[0:1], mat[1:2])[0][0]) * 100
        except Exception:
            sem = 0.0

        final_score = round(min(99.0, max(0.0,
            0.45 * skill_score + 0.25 * exp_score + 0.10 * edu_score + 0.20 * sem)), 1)

        tier = "High" if final_score >= 75 else ("Medium" if final_score >= 45 else "Low")
        feature_vector = {
            "Skill Score": round(skill_score, 1),
            "Exp Score":   round(exp_score, 1),
            "Edu Score":   round(edu_score, 1),
            "Semantic Score": round(sem, 1),
        }

    return {
        "final_score":     final_score,
        "tier":            tier,
        "matched_skills":  matched,
        "missing_skills":  missing,
        "feature_vector":  feature_vector,
    }


def calculate_custom_score(job_text, cv_text):
    """Wrapper tiện ích để đánh giá trực tiếp trên cặp (job_text, cv_text)."""
    jd_skills = extract_skills_from_text(job_text)
    return calculate_ml_score(job_text, cv_text, jd_skills)

# ==============================================================================
# 6. HYBRID AI SYNTHESIS — SINH GỢI Ý NHẬN XÉT (GEMINI + RULE-BASED FALLBACK)
# ==============================================================================
def get_ai_suggestion(job_text, cv_text, metrics):
    """Sinh lời nhận xét chuyên sâu bằng Gemini hoặc Rule-based khi không có API."""
    has_internet = False
    if genai_client:
        try:
            import socket
            socket.create_connection(('8.8.8.8', 53), timeout=0.8)
            has_internet = True
        except Exception:
            has_internet = False

    if genai_client and has_internet:
        prompt = f"""Bạn là Giám đốc Tuyển dụng. Phân tích ngắn gọn (3-4 câu) mức độ phù hợp của ứng viên.

[JD]: {job_text[:1200]}
[CV]: {cv_text[:1500]}
[Kết quả ML]: Điểm={metrics['final_score']}%, Phân loại={metrics['tier']}, Kỹ năng khớp={metrics['matched_skills'][:6]}, Kỹ năng thiếu={metrics['missing_skills'][:4]}

Trả về JSON: {{"suggestions": "..."}}"""
        try:
            resp = genai_client.generate_content(prompt, request_options={"timeout": 3.0})
            m = re.search(r'\{.*\}', resp.text, re.DOTALL)
            if m:
                return json.loads(m.group(0)).get("suggestions", "")
        except Exception as e:
            print(f"[WARN] Gemini error: {e}", file=sys.stderr)

    score, tier = metrics['final_score'], metrics['tier']
    matched_str = ", ".join(metrics['matched_skills'][:5]) or "chưa phát hiện rõ"
    missing_str = ", ".join(metrics['missing_skills'][:4])

    if tier == "High":
        return (f"Hồ sơ xuất sắc! Ứng viên đáp ứng tốt các kỹ năng cốt lõi ({matched_str}). "
                f"Điểm so khớp: {score}% — Nên sắp xếp lịch phỏng vấn sớm.")
    elif tier == "Medium":
        lack = f" Cần xem thêm về: {missing_str}." if missing_str else ""
        return (f"Hồ sơ tiềm năng, đáp ứng được {len(metrics['matched_skills'])} kỹ năng yêu cầu. "
                f"Điểm so khớp: {score}%.{lack} Có thể cân nhắc phỏng vấn vòng 1.")
    else:
        return (f"Hồ sơ chưa đạt mức kỳ vọng (Điểm: {score}%). "
                f"Còn thiếu các kỹ năng trọng tâm: {missing_str or 'nhiều kỹ năng chuyên môn'}.")

# ==============================================================================
# 7. PIPELINE SO KHỚP CHÍNH (MAIN MATCHING PIPELINE)
# ==============================================================================
def match_cvs(job_data, cv_list):
    job_text = "\n".join([
        job_data.get("title", ""),
        job_data.get("description", ""),
        job_data.get("requirements", ""),
    ])
    jd_skills = extract_skills_from_text(job_text)

    results = []
    for cv in cv_list:
        cv_id    = cv.get("id")
        cv_title = cv.get("title", "")
        content  = cv.get("content", "")

        if isinstance(content, str):
            if '<' in content and '>' in content:
                content = re.sub(r'<[^>]+>', ' ', content)
                content = re.sub(r'\s+', ' ', content).strip()
            elif content.startswith('/CV/View/') or '/CV/View/' in content:
                try:
                    import pyodbc
                    conn_str = 'DRIVER={ODBC Driver 17 for SQL Server};SERVER=.;DATABASE=JobMarket;Trusted_Connection=yes;'
                    with pyodbc.connect(conn_str, timeout=2) as conn:
                        cursor = conn.cursor()
                        m_id = re.search(r'/CV/View/(\d+)', content)
                        if m_id:
                            r_id = int(m_id.group(1))
                            cursor.execute('SELECT HtmlContent FROM Resumes WHERE ResumeID = ?', (r_id,))
                            row = cursor.fetchone()
                            if row and row[0]:
                                content = re.sub(r'<[^>]+>', ' ', row[0])
                                content = re.sub(r'\s+', ' ', content).strip()
                except Exception:
                    pass

        if isinstance(content, str) and content.lower().endswith(".pdf"):
            for candidate_path in [
                content,
                os.path.join(os.getcwd(), "JobMarket.Web", "wwwroot", content.lstrip("/")),
                os.path.join(os.getcwd(), "wwwroot", content.lstrip("/")),
                os.path.join(os.getcwd(), content.lstrip("/")),
            ]:
                if os.path.exists(candidate_path):
                    pdf_text = extract_text_from_pdf(candidate_path)
                    if pdf_text.strip():
                        content = pdf_text
                        break

        metrics    = calculate_ml_score(job_text, content, jd_skills)
        suggestion = get_ai_suggestion(job_text, content, metrics)

        results.append({
            "id":             cv_id,
            "title":          cv_title,
            "score":          metrics["final_score"],
            "tier":           metrics["tier"],
            "matched_skills": metrics["matched_skills"],
            "missing_skills": metrics["missing_skills"],
            "suggestions":    suggestion,
            "details":        metrics["feature_vector"],
        })

    return sorted(results, key=lambda x: x["score"], reverse=True)

# ==============================================================================
# 8. CHƯƠNG TRÌNH THỰC THI (CLI INTERFACE)
# ==============================================================================
if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser(description="AI CV Matcher Engine — JobMarket")
    parser.add_argument("data_file", help="Path to input JSON file (job + cvs)")
    args = parser.parse_args()

    try:
        with open(args.data_file, "r", encoding="utf-8") as f:
            data = json.load(f)
        job_data = data.get("job")
        cv_list  = data.get("cvs", [])
        if not job_data or not cv_list:
            print(json.dumps({"error": "Invalid data format"}))
            sys.exit(1)
        results = match_cvs(job_data, cv_list)
        print(json.dumps({"results": results}, ensure_ascii=True, indent=4))
    except Exception as ex:
        print(json.dumps({"error": str(ex)}), file=sys.stderr)
        sys.exit(1)

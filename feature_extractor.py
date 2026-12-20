"""
================================================================================
Feature Extractor Module — dùng chung bởi train_local_model.py và cv_matcher.py
Tác giả: Võ Tuấn Việt - MSSV: 2224801030324
================================================================================
"""
import numpy as np
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.metrics.pairwise import cosine_similarity
from sklearn.base import BaseEstimator, TransformerMixin


class MultiFeatureExtractor(BaseEstimator, TransformerMixin):
    """
    Trích xuất 6 vector đặc trưng số từ cặp (JD text, CV text):
      1. skill_ratio    — Tỷ lệ trùng khớp kỹ năng (Skill Overlap / JD skill count)
      2. matched_count  — Số kỹ năng khớp tuyệt đối
      3. missing_count  — Số kỹ năng còn thiếu
      4. exp_ratio      — Tỷ lệ kinh nghiệm CV / JD (cap 2.0)
      5. edu_ratio      — Tỷ lệ xếp hạng học vấn CV / JD
      6. cosine_sim     — Độ tương đồng ngữ nghĩa TF-IDF Cosine
    """
    def __init__(self):
        self.vectorizer = TfidfVectorizer(ngram_range=(1, 2), sublinear_tf=True, min_df=1, max_features=20000)

    def fit(self, X, y=None):
        # Import lazy để tránh vòng lặp circular import
        from cv_matcher import extract_skills_from_text, extract_years_of_experience, extract_education_level
        all_texts = [f"{jd} {cv}" for jd, cv in X]
        self.vectorizer.fit(all_texts)
        return self

    def transform(self, X):
        from cv_matcher import extract_skills_from_text, extract_years_of_experience, extract_education_level

        edu_rank = {"Tiến sĩ": 5, "Thạc sĩ": 4, "Đại học": 3, "Cao đẳng": 2, "Chứng chỉ": 1, "Khác": 1}
        features = []

        for jd_text, cv_text in X:
            jd_skills = extract_skills_from_text(jd_text)
            cv_skills = extract_skills_from_text(cv_text)
            matched   = cv_skills & jd_skills
            missing   = jd_skills - cv_skills

            skill_ratio = len(matched) / len(jd_skills) if jd_skills else 0.5

            jd_exp  = extract_years_of_experience(jd_text)
            cv_exp  = extract_years_of_experience(cv_text)
            exp_ratio = min(2.0, cv_exp / jd_exp) if jd_exp > 0 else 1.0

            jd_edu_r = edu_rank.get(extract_education_level(jd_text), 3)
            cv_edu_r = edu_rank.get(extract_education_level(cv_text), 3)
            edu_ratio = cv_edu_r / jd_edu_r if jd_edu_r > 0 else 1.0

            try:
                mat = self.vectorizer.transform([jd_text, cv_text])
                cosine_sim = float(cosine_similarity(mat[0:1], mat[1:2])[0][0])
            except Exception:
                cosine_sim = 0.3

            features.append([skill_ratio, len(matched), len(missing), exp_ratio, edu_ratio, cosine_sim])

        return np.array(features)

"""
================================================================================
SCRIPT ĐÁNH GIÁ THỰC NGHIỆM SO SÁNH BASELINE TF-IDF VÀ MÔ HÌNH ML ĐA TIÊU CHÍ
Đề tài: Hệ thống Sàn giao dịch việc làm JobMarket - Phân hệ AI Matching
Tác giả: Võ Tuấn Việt - MSSV: 2224801030324
================================================================================
"""
import sys
import os
import json

if hasattr(sys.stdout, 'reconfigure'):
    sys.stdout.reconfigure(encoding='utf-8')
if hasattr(sys.stderr, 'reconfigure'):
    sys.stderr.reconfigure(encoding='utf-8')

import numpy as np
from cv_matcher import calculate_custom_score, extract_skills_from_text, preprocess_text
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.metrics.pairwise import cosine_similarity

TEST_SAMPLES = [
    {
        "jd_title": "Backend .NET Core Developer (2-3 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 2-3 năm kinh nghiệm lập trình C#, .NET Core, ASP.NET Core MVC, Entity Framework Core, SQL Server. Hiểu biết về RESTful API, Docker, Microservices, Redis.",
        "cv_title": "CV 01: Senior .NET Engineer",
        "cv_content": "Kỹ sư CNTT Đại học Bách Khoa. 4 năm kinh nghiệm chuyên sâu về C#, .NET Core, ASP.NET Core MVC, RESTful API, Entity Framework Core, SQL Server, Redis, Docker, Microservices.",
        "hr_ground_truth": 90.0,
        "hr_matched_skills": ["C#", ".NET Core", "ASP.NET Core MVC", "Entity Framework Core", "SQL Server", "RESTful API", "Docker", "Microservices", "Redis"]
    },
    {
        "jd_title": "Backend .NET Core Developer (2-3 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 2-3 năm kinh nghiệm lập trình C#, .NET Core, ASP.NET Core MVC, Entity Framework Core, SQL Server. Hiểu biết về RESTful API, Docker, Microservices, Redis.",
        "cv_title": "CV 02: Fresher .NET mới ra trường",
        "cv_content": "Cử nhân CNTT Đại học Công nghệ. Mới tốt nghiệp, có 1 năm làm đồ án với C#, .NET Core, ASP.NET Core MVC, SQL Server. Chưa biết Docker, Redis và Microservices.",
        "hr_ground_truth": 58.0,
        "hr_matched_skills": ["C#", ".NET Core", "ASP.NET Core MVC", "SQL Server"]
    },
    {
        "jd_title": "Backend .NET Core Developer (2-3 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 2-3 năm kinh nghiệm lập trình C#, ASP.NET Core MVC, Entity Framework Core, SQL Server. Hiểu biết về RESTful API, Docker, Microservices, Redis.",
        "cv_title": "CV 03: Frontend ReactJS (Trái mảng)",
        "cv_content": "Cử nhân CNTT. 2 năm kinh nghiệm phát triển giao diện web với React, HTML5, CSS3, JavaScript, TypeScript, Redux, TailwindCSS. Không làm backend .NET.",
        "hr_ground_truth": 16.0,
        "hr_matched_skills": []
    },
    {
        "jd_title": "Frontend React Developer (2 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 2 năm kinh nghiệm React, TypeScript, HTML5, CSS3, TailwindCSS, RESTful API, Next.js, Redux.",
        "cv_title": "CV 04: Senior React/Next.js Dev",
        "cv_content": "Đại học CNTT. 3 năm kinh nghiệm React, Next.js, TypeScript, Redux, HTML5, CSS3, TailwindCSS, RESTful API.",
        "hr_ground_truth": 94.0,
        "hr_matched_skills": ["React", "Next.js", "TypeScript", "Redux", "HTML5", "CSS3", "TailwindCSS", "RESTful API"]
    },
    {
        "jd_title": "AI / Machine Learning Engineer (2 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 2 năm kinh nghiệm Python, Machine Learning, Deep Learning, PyTorch, Scikit-learn, NLP, FastAPI.",
        "cv_title": "CV 05: AI & NLP Engineer",
        "cv_content": "Thạc sĩ Khoa học Máy tính. 3 năm kinh nghiệm Python, Machine Learning, Deep Learning, PyTorch, Scikit-learn, NLP, FastAPI, Docker.",
        "hr_ground_truth": 95.0,
        "hr_matched_skills": ["Python", "Machine Learning", "Deep Learning", "PyTorch", "Scikit-learn", "NLP", "FastAPI"]
    },
    {
        "jd_title": "Digital Marketing Specialist (2 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 2 năm kinh nghiệm Digital Marketing, SEO, SEM / Google Ads, Facebook Ads, Content Marketing, Google Analytics (GA4).",
        "cv_title": "CV 06: Digital Marketing Lead",
        "cv_content": "Cử nhân Marketing ĐH Kinh tế. 3 năm kinh nghiệm Digital Marketing, triển khai SEO, Google Ads, Facebook Ads, Content Marketing và đo lường Google Analytics (GA4).",
        "hr_ground_truth": 93.0,
        "hr_matched_skills": ["Digital Marketing", "SEO", "SEM / Google Ads", "Facebook Ads", "Content Marketing", "Google Analytics (GA4)"]
    },
    {
        "jd_title": "Chuyên viên Kế toán Tổng hợp (3 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 3 năm kinh nghiệm Kế toán tổng hợp, Kế toán thuế, Phân tích tài chính, chuẩn mực VAS, phần mềm SAP ERP, MISA.",
        "cv_title": "CV 07: Kế toán Tổng hợp Senior",
        "cv_content": "Cử nhân Học viện Tài chính. 4 năm kinh nghiệm Kế toán tổng hợp, Kế toán thuế, Phân tích tài chính, nắm vững chuẩn mực VAS, sử dụng thành thạo SAP ERP và MISA.",
        "hr_ground_truth": 94.0,
        "hr_matched_skills": ["General Accounting", "Tax Accounting", "Financial Analysis", "VAS (Kế toán VN)", "SAP ERP", "MISA / Fast"]
    },
    {
        "jd_title": "Chuyên viên Tuyển dụng IT (HR / Talent Acquisition)",
        "jd_req": "Yêu cầu 2 năm kinh nghiệm Tuyển dụng, Tuyển dụng IT, Quản trị nhân sự HRBP, Luật lao động, đánh giá KPI, C&B.",
        "cv_title": "CV 08: Senior IT Recruiter",
        "cv_content": "Cử nhân Quản trị Nhân lực. 3 năm kinh nghiệm Tuyển dụng, chuyên sâu Tuyển dụng IT, nắm vững Luật lao động, đánh giá KPI, C&B và Quản trị nhân sự HRBP.",
        "hr_ground_truth": 93.0,
        "hr_matched_skills": ["Talent Acquisition", "IT Recruitment", "HRBP", "Labor Law", "KPI / OKR Appraisal", "C&B (Lương thưởng)"]
    },
    {
        "jd_title": "Business Development Manager B2B (3 năm kinh nghiệm)",
        "jd_req": "Yêu cầu 3 năm kinh nghiệm Kinh doanh B2B, Phát triển kinh doanh, Quản lý khách hàng trọng điểm, Đàm phán, Quản trị CRM Salesforce.",
        "cv_title": "CV 09: B2B Sales Manager",
        "cv_content": "Cử nhân ĐH Ngoại Thương. 4 năm kinh nghiệm Kinh doanh B2B, Phát triển kinh doanh, Quản lý khách hàng trọng điểm, kỹ năng Đàm phán chốt sale và dùng CRM Salesforce.",
        "hr_ground_truth": 92.0,
        "hr_matched_skills": ["B2B Sales", "Business Development", "Key Account Management", "Negotiation & Closing", "CRM (Salesforce/HubSpot)"]
    },
    {
        "jd_title": "Fullstack Developer (Node.js & React)",
        "jd_req": "Thành thạo Node.js, Express.js, React, MongoDB, Git. Yêu cầu 2 năm kinh nghiệm.",
        "cv_title": "CV 10: Kế toán ứng tuyển IT (Trái ngành)",
        "cv_content": "Cử nhân Kế toán 3 năm kinh nghiệm làm Kế toán thuế, phần mềm MISA, Hóa đơn điện tử, Báo cáo tài chính. Không biết lập trình.",
        "hr_ground_truth": 10.0,
        "hr_matched_skills": []
    }
]


def run_evaluation():
    print("=" * 90)
    print("BÁO CÁO ĐÁNH GIÁ THỰC NGHIỆM: SO SÁNH TF-IDF THUẦN TÚY VÀ MÔ HÌNH HỌC MÁY ĐA TIÊU CHÍ")
    print("=" * 90)

    tfidf_scores = []
    proposed_scores = []
    ground_truth_scores = []

    skill_precisions = []
    skill_recalls = []

    print(f"{'Mẫu Hồ sơ Kiểm thử (Test Case)':<36} | {'Chuyên gia HR':<14} | {'TF-IDF Cũ':<12} | {'Mô hình AI Mới':<14}")
    print("-" * 90)

    for sample in TEST_SAMPLES:
        jd_text = sample["jd_title"] + " " + sample["jd_req"]
        cv_text = sample["cv_content"]
        gt = sample["hr_ground_truth"]

        p_jd = preprocess_text(jd_text)
        p_cv = preprocess_text(cv_text)
        vec = TfidfVectorizer(ngram_range=(1, 2))
        mat = vec.fit_transform([p_jd, p_cv])
        tfidf_score = round(float(cosine_similarity(mat[0:1], mat[1:2])[0][0]) * 100.0, 1)

        metrics = calculate_custom_score(jd_text, cv_text)
        proposed_score = metrics["final_score"]

        tfidf_scores.append(tfidf_score)
        proposed_scores.append(proposed_score)
        ground_truth_scores.append(gt)

        detected = set(metrics["matched_skills"])
        actual = set(sample["hr_matched_skills"])
        tp = len(detected.intersection(actual))
        prec = tp / len(detected) if len(detected) > 0 else (1.0 if len(actual) == 0 else 0.0)
        rec = tp / len(actual) if len(actual) > 0 else (1.0 if len(detected) == 0 else 0.0)
        skill_precisions.append(prec)
        skill_recalls.append(rec)

        print(f"{sample['cv_title']:<36} | {gt:<14.1f} | {tfidf_score:<12.1f} | {proposed_score:<14.1f}")

    print("=" * 90)
    print("TỔNG HỢP CHỈ SỐ ĐO LƯỜNG HỌC THUẬT TRÊN TẬP BENCHMARK CHUYÊN GIA HR:")
    print("=" * 90)

    mae_tfidf = float(np.mean(np.abs(np.array(tfidf_scores) - np.array(ground_truth_scores))))
    mae_proposed = float(np.mean(np.abs(np.array(proposed_scores) - np.array(ground_truth_scores))))
    rmse_tfidf = float(np.sqrt(np.mean((np.array(tfidf_scores) - np.array(ground_truth_scores)) ** 2)))
    rmse_proposed = float(np.sqrt(np.mean((np.array(proposed_scores) - np.array(ground_truth_scores)) ** 2)))

    corr_tfidf = float(np.corrcoef(tfidf_scores, ground_truth_scores)[0, 1])
    corr_proposed = float(np.corrcoef(proposed_scores, ground_truth_scores)[0, 1])

    avg_prec = float(np.mean(skill_precisions) * 100.0)
    avg_rec = float(np.mean(skill_recalls) * 100.0)
    f1_skill = (2 * avg_prec * avg_rec) / (avg_prec + avg_rec) if (avg_prec + avg_rec) > 0 else 0.0
    improvement_pct = (mae_tfidf - mae_proposed) / mae_tfidf * 100.0

    print(f"1. Sai số tuyệt đối trung bình (MAE - Càng thấp càng chính xác):")
    print(f"   - Phương pháp TF-IDF Cosine truyền thống: {mae_tfidf:.2f} điểm (RMSE = {rmse_tfidf:.2f})")
    print(f"   - Mô hình AI Đa tiêu chí đề xuất:         {mae_proposed:.2f} điểm (RMSE = {rmse_proposed:.2f}) -> Giảm sai số {improvement_pct:.1f}%")
    print()
    print(f"2. Hệ số tương quan Pearson (r) so với Chuyên gia HR (Càng gần 1.0 càng tốt):")
    print(f"   - Phương pháp TF-IDF Cosine truyền thống: r = {corr_tfidf:.4f}")
    print(f"   - Mô hình AI Đa tiêu chí đề xuất:         r = {corr_proposed:.4f}")
    print()
    print(f"3. Hiệu năng Bóc tách Thực thể Kỹ năng (NER trên Bộ từ điển 320 Kỹ năng):")
    print(f"   - Độ chính xác (Precision):               {avg_prec:.2f}%")
    print(f"   - Độ bao phủ (Recall):                    {avg_rec:.2f}%")
    print(f"   - Điểm F1-Score tổng hợp:                 {f1_skill:.2f}%")
    print("=" * 90)


if __name__ == "__main__":
    run_evaluation()

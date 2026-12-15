"""
================================================================================
SCRIPT HUẤN LUYỆN MÔ HÌNH HỌC MÁY NỘI BỘ (LOCAL AI MODEL TRAINING PIPELINE)
Đề tài: Hệ thống Sàn giao dịch việc làm JobMarket - Phân hệ AI Matching
Tác giả: Võ Tuấn Việt - MSSV: 2224801030324
================================================================================
Đóng góp kỹ thuật & Thông số phục vụ Hội đồng Bảo vệ Đồ án:
  1. Bộ từ điển 320 Kỹ năng chuẩn hóa (Canonical Skills) & 1.144 Từ khóa đa ngành
     (skill_taxonomy_300.json) chia thành 10 nhóm lĩnh vực.
  2. Tập dữ liệu huấn luyện 785 cặp JD-CV đa ngành có gán nhãn chuẩn
     (720 mẫu từ ai_training_dataset.csv + 65 mẫu Benchmark thực tế).
  3. Bộ trích xuất MultiFeatureExtractor — 6 vector đặc trưng số đa tiêu chí:
     - F1: Skill Overlap Ratio (Tỷ lệ trùng khớp kỹ năng yêu cầu)
     - F2: Matched Skill Count (Số lượng kỹ năng khớp tuyệt đối)
     - F3: Missing Skill Count (Số lượng kỹ năng trọng tâm còn thiếu)
     - F4: Experience Gap Ratio (Tỷ lệ số năm kinh nghiệm CV / JD)
     - F5: Education Rank Ratio (Tỷ lệ bậc học vấn CV / JD)
     - F6: TF-IDF Bi-gram Cosine Semantic Similarity (Độ tương đồng ngữ nghĩa)
  4. Huấn luyện kết hợp 2 mô hình Học máy (Ensemble Learning):
     - RandomForestRegressor (n_estimators=300, max_depth=10) -> Dự đoán điểm %
     - GradientBoostingClassifier (n_estimators=150, max_depth=4) -> Phân lớp High/Medium/Low
  5. Kiểm định nghiêm ngặt: Chia 80/20 Stratified Train/Test + 5-Fold Cross-Validation,
     đo lường MAE, RMSE, R2, Pearson r, Accuracy, Precision, Recall, F1-Score,
     Confusion Matrix và Feature Importance.
================================================================================
"""

import sys
import os
import csv
import json
import time
import pickle

if hasattr(sys.stdout, 'reconfigure'):
    sys.stdout.reconfigure(encoding='utf-8')
if hasattr(sys.stderr, 'reconfigure'):
    sys.stderr.reconfigure(encoding='utf-8')

import numpy as np
from sklearn.ensemble import RandomForestRegressor, GradientBoostingClassifier
from sklearn.model_selection import train_test_split, cross_val_score, StratifiedKFold, KFold
from sklearn.metrics import (
    mean_absolute_error,
    mean_squared_error,
    r2_score,
    accuracy_score,
    precision_recall_fscore_support,
    classification_report,
    confusion_matrix
)

from feature_extractor import MultiFeatureExtractor
from cv_matcher import SKILL_TAXONOMY

# ==============================================================================
# 1. TẬP BENCHMARK CỐ ĐỊNH (65 CẶP JD-CV THỰC TẾ) + ĐỌC TỪ AI_TRAINING_DATASET.CSV
# ==============================================================================
BENCHMARK_DATA = [
    ("Backend .NET Core Developer. Yêu cầu: C#, ASP.NET Core, SQL Server, Docker, Microservices, 3 năm kinh nghiệm.",
     "Kỹ sư CNTT ĐH Bách Khoa. 4 năm kinh nghiệm C#, .NET Core, ASP.NET Core, SQL Server, Docker, Redis, Microservices.", 90.0, "High", "IT - Backend .NET"),
    ("Backend .NET Core Developer. Yêu cầu: C#, ASP.NET Core, SQL Server, Docker, 2 năm kinh nghiệm.",
     "Cử nhân CNTT. 1.5 năm kinh nghiệm C#, ASP.NET Core, Entity Framework, SQL Server. Biết cơ bản Docker.", 74.0, "Medium", "IT - Backend .NET"),
    ("Backend .NET Core Developer. Yêu cầu: C#, ASP.NET Core, SQL Server, 2 năm kinh nghiệm.",
     "Sinh viên mới tốt nghiệp. Đồ án C#, ASP.NET Core MVC, SQL Server. Chưa có kinh nghiệm thực tế.", 48.0, "Medium", "IT - Backend .NET"),
    ("Backend .NET Core Developer. Yêu cầu: C#, ASP.NET Core, SQL Server, Docker.",
     "Lập trình viên Frontend. 2 năm kinh nghiệm ReactJS, HTML5, CSS3, JavaScript, Redux. Không biết C#.", 18.0, "Low", "IT - Backend .NET"),
    (".NET Developer, Yêu cầu: C#, WPF, SQL Server, LINQ, 2 năm.",
     "2 năm kinh nghiệm C#, WPF, Entity Framework, LINQ, SQL Server. Có kinh nghiệm CI/CD với Azure DevOps.", 88.0, "High", "IT - Backend .NET"),
    (".NET Developer, Yêu cầu: C#, WPF, SQL Server, 1 năm.",
     "Fresher C#. Tự học .NET 6 tháng, làm project nhỏ WinForms, SQL Server cơ bản.", 52.0, "Medium", "IT - Backend .NET"),
    ("Senior .NET Architect, 5 năm kinh nghiệm, Clean Architecture, CQRS, Microservices, Azure.",
     "2 năm kinh nghiệm .NET, biết cơ bản Clean Architecture, chưa làm Microservices.", 30.0, "Low", "IT - Backend .NET"),
    ("Frontend ReactJS Developer. Yêu cầu: React, TypeScript, HTML5, CSS3, Redux, REST API, 2 năm kinh nghiệm.",
     "3 năm kinh nghiệm Frontend ReactJS, Next.js, TypeScript, Redux Toolkit, TailwindCSS, RESTful API.", 93.0, "High", "IT - Frontend React/Vue"),
    ("Frontend ReactJS Developer. Yêu cầu: React, TypeScript, HTML5, CSS3, Redux, 2 năm kinh nghiệm.",
     "1 năm kinh nghiệm ReactJS, JavaScript, HTML5, CSS3, Bootstrap. Đang học TypeScript.", 65.0, "Medium", "IT - Frontend React/Vue"),
    ("Frontend ReactJS Developer. Yêu cầu: React, TypeScript, HTML5, CSS3.",
     "Thạc sĩ Khoa học Dữ liệu. 3 năm Python, PyTorch, Machine Learning, Pandas. Không biết React.", 15.0, "Low", "IT - Frontend React/Vue"),
    ("Frontend Vue.js Developer. Yêu cầu: Vue.js, Vuex, Nuxt.js, JavaScript, 1 năm.",
     "2 năm kinh nghiệm Vue.js 3, Pinia, Nuxt.js, JavaScript, TailwindCSS.", 90.0, "High", "IT - Frontend React/Vue"),
    ("Frontend Vue.js Developer. Yêu cầu: Vue.js, JavaScript, 1 năm.",
     "1 năm kinh nghiệm ReactJS. Chưa dùng Vue.js, chỉ biết JavaScript cơ bản.", 35.0, "Low", "IT - Frontend React/Vue"),
    ("Angular Developer, Yêu cầu: Angular, TypeScript, RxJS, 2 năm.",
     "2 năm Angular 12+, TypeScript, RxJS, NgRx, REST API.", 89.0, "High", "IT - Frontend React/Vue"),
    ("Angular Developer, Yêu cầu: Angular, TypeScript, 2 năm.",
     "2 năm ReactJS TypeScript. Chưa làm Angular, nhưng biết TypeScript tốt.", 45.0, "Medium", "IT - Frontend React/Vue"),
    ("Java Backend Developer. Yêu cầu: Java, Spring Boot, Hibernate, MySQL, Docker, 2 năm.",
     "Lập trình viên Java. 2.5 năm Java, Spring Boot, Spring MVC, JPA, MySQL, Docker, Git.", 88.0, "High", "IT - Java Enterprise"),
    ("Java Backend Developer. Yêu cầu: Java, Spring Boot, MySQL.",
     "3 năm PHP, Laravel, MySQL, WordPress. Biết cơ bản cú pháp Java.", 38.0, "Low", "IT - Java Enterprise"),
    ("Java Developer, Spring Boot, Microservices, Kafka, 3 năm.",
     "3 năm Java Spring Boot, JPA, MySQL, Docker. Chưa làm Kafka và Microservices.", 65.0, "Medium", "IT - Java Enterprise"),
    ("Java Developer, Spring Boot, 1 năm kinh nghiệm.",
     "Sinh viên thực tập, làm đồ án Java Spring Boot, Hibernate, MySQL.", 60.0, "Medium", "IT - Java Enterprise"),
    ("AI / Machine Learning Engineer. Yêu cầu: Python, PyTorch, NLP, Computer Vision, 2 năm.",
     "Kỹ sư AI. 3 năm Python, PyTorch, Scikit-learn, NLP, Transformers, OpenCV.", 95.0, "High", "IT - AI & Data Science"),
    ("Data Engineer. Yêu cầu: Python, SQL Server, Apache Spark, Apache Airflow, ETL, 2 năm.",
     "2.5 năm Python, SQL Server, Apache Spark, Apache Airflow, Pandas, ETL pipeline.", 90.0, "High", "IT - AI & Data Science"),
    ("Data Analyst. Yêu cầu: Python, SQL Server, Power BI, Excel, 1 năm.",
     "1 năm kinh nghiệm phân tích dữ liệu: Python Pandas, SQL Server, Tableau, Excel.", 78.0, "High", "IT - AI & Data Science"),
    ("Data Analyst. Yêu cầu: Python, SQL Server, Power BI.",
     "Kế toán 5 năm kinh nghiệm, thành thạo Excel, biết SQL cơ bản, chưa biết Python.", 32.0, "Low", "IT - AI & Data Science"),
    ("ML Engineer, Yêu cầu: Python, Scikit-learn, TensorFlow, 2 năm.",
     "1 năm học machine learning, biết Python, Scikit-learn. Chưa dùng TensorFlow.", 55.0, "Medium", "IT - AI & Data Science"),
    ("Python Backend Developer, Django, PostgreSQL, Redis, 2 năm.",
     "2 năm Python Django, PostgreSQL, Redis, REST API, Docker.", 88.0, "High", "IT - AI & Data Science"),
    ("Python Backend Developer, FastAPI, PostgreSQL, 1 năm.",
     "Fresher Python. Học FastAPI 3 tháng, làm project nhỏ CRUD PostgreSQL.", 55.0, "Medium", "IT - AI & Data Science"),
    ("DevOps Engineer. Yêu cầu: Docker, Kubernetes, AWS, CI/CD, Linux, 3 năm.",
     "Chuyên viên DevOps. 4 năm Docker, K8s, AWS, Jenkins, GitHub Actions, Linux Ubuntu.", 94.0, "High", "IT - DevOps & Cloud"),
    ("DevOps Engineer, Yêu cầu: Docker, CI/CD, Linux, 2 năm.",
     "1 năm kinh nghiệm Docker, GitHub Actions, Ubuntu cơ bản.", 60.0, "Medium", "IT - DevOps & Cloud"),
    ("Cloud Engineer AWS, Yêu cầu: AWS, Terraform, Python, 2 năm.",
     "2 năm AWS EC2, S3, Lambda, RDS, Terraform, Python scripting.", 88.0, "High", "IT - DevOps & Cloud"),
    ("Cloud Engineer Azure, Yêu cầu: Azure, Azure DevOps, .NET, 2 năm.",
     "2 năm Azure, Azure DevOps, C# .NET. Chưa làm Terraform.", 80.0, "High", "IT - DevOps & Cloud"),
    ("DevOps Junior, Yêu cầu: Docker, Git, Linux, 1 năm.",
     "Sinh viên vừa tốt nghiệp, biết Git, Linux Ubuntu, Docker cơ bản từ thực tập.", 70.0, "Medium", "IT - DevOps & Cloud"),
    ("Mobile Flutter Developer. Yêu cầu: Flutter, Dart, RESTful API, 1 năm.",
     "2 năm Flutter, Dart, Bloc, RESTful API, SQLite.", 90.0, "High", "IT - Mobile Flutter/Native"),
    ("Mobile Flutter Developer. Yêu cầu: Flutter, Dart, 1 năm.",
     "Lập trình viên Android Kotlin 2 năm. Chưa dùng Flutter.", 30.0, "Low", "IT - Mobile Flutter/Native"),
    ("iOS Developer, Yêu cầu: Swift, SwiftUI, Xcode, 2 năm.",
     "2 năm iOS Swift, SwiftUI, Combine, Xcode, RESTful API.", 88.0, "High", "IT - Mobile Flutter/Native"),
    ("Android Developer, Yêu cầu: Kotlin, Android SDK, MVVM, 2 năm.",
     "2 năm Android Kotlin, Jetpack Compose, Coroutines, Retrofit, SQLite.", 88.0, "High", "IT - Mobile Flutter/Native"),
    ("Automation Test Engineer. Yêu cầu: Selenium, Postman, JMeter, Unit Test, 2 năm.",
     "2 năm Automation Testing Selenium WebDriver, Java, Postman, JMeter, CI/CD.", 86.0, "High", "IT - QA / Automation Test"),
    ("QA Engineer, Yêu cầu: Manual Testing, Jira, SQL Server, 1 năm.",
     "1 năm kiểm thử thủ công Manual Testing, Jira, SQL Server cơ bản.", 80.0, "High", "IT - QA / Automation Test"),
    ("Automation QA, Cypress, JavaScript, Postman, 1 năm.",
     "1 năm Cypress, JavaScript, Postman API Testing, GitHub Actions.", 82.0, "High", "IT - QA / Automation Test"),
    ("Fullstack Developer (.NET & React). Yêu cầu: C#, ASP.NET Core, ReactJS, SQL Server, 2 năm.",
     "Fullstack 3 năm: C#, .NET Core, Web API, ReactJS, TypeScript, SQL Server, Docker.", 96.0, "High", "IT - Backend .NET"),
    ("Fullstack Node.js + Vue.js. Yêu cầu: Node.js, Express, Vue.js, MongoDB, 2 năm.",
     "2 năm Node.js, Express, Vue.js 3, MongoDB, Docker, REST API.", 88.0, "High", "IT - Frontend React/Vue"),
    ("Fullstack PHP + React. Yêu cầu: PHP, Laravel, ReactJS, MySQL, 2 năm.",
     "3 năm PHP Laravel, ReactJS, MySQL, Redis, Git.", 90.0, "High", "IT - Frontend React/Vue"),
    ("Fullstack Java Spring + Angular. Yêu cầu: Java, Spring Boot, Angular, PostgreSQL, 2 năm.",
     "1.5 năm Java Spring Boot, Angular, PostgreSQL.", 72.0, "Medium", "IT - Java Enterprise"),
    ("Senior Software Architect, 5 năm, Microservices, Clean Architecture, AWS.",
     "Sinh viên năm cuối CNTT, tìm vị trí thực tập.", 12.0, "Low", "IT - Backend .NET"),
    ("Senior Data Scientist, 5 năm, Python, Deep Learning, MLOps.",
     "Nhân viên kinh doanh 3 năm, thành thạo Excel, kỹ năng thuyết trình tốt.", 8.0, "Low", "IT - AI & Data Science"),
    ("Backend Node.js Developer, Yêu cầu: Node.js, Express, MongoDB, Redis, 2 năm.",
     "Graphic Designer 3 năm, Adobe Photoshop, Adobe Illustrator. Không biết lập trình.", 5.0, "Low", "IT - Frontend React/Vue"),
    ("Kế toán trưởng, Yêu cầu: Excel, SAP ERP, Kế toán tổng hợp, 5 năm.",
     "Lập trình viên .NET 4 năm kinh nghiệm, C#, SQL Server, Docker.", 10.0, "Low", "Finance & Accounting"),
    ("Backend .NET Developer, C#, SQL Server, Docker, 2 năm.",
     "Lập trình viên .NET 1 năm, biết C# cơ bản, SQL Server. Chưa làm Docker.", 58.0, "Medium", "IT - Backend .NET"),
    ("Data Engineer, Python, Apache Spark, SQL Server, 2 năm.",
     "1 năm Python, SQL Server, Pandas. Chưa làm Apache Spark và pipeline ETL.", 50.0, "Medium", "IT - AI & Data Science"),
    ("Node.js Backend, Yêu cầu Node.js, MongoDB, RESTful API, 1 năm.",
     "1 năm Express.js, Node.js, MongoDB, RESTful API. Chưa biết Docker.", 72.0, "Medium", "IT - Frontend React/Vue"),
    ("React Native Developer, Yêu cầu: React Native, JavaScript, 1 năm.",
     "6 tháng làm React Native, biết JavaScript, Redux. Còn ít kinh nghiệm.", 60.0, "Medium", "IT - Mobile Flutter/Native"),
    ("PHP Developer, Yêu cầu: PHP, Laravel, MySQL, RESTful API, 1 năm.",
     "2 năm PHP, Laravel, MySQL, RESTful API. Có làm thêm Vue.js frontend.", 88.0, "High", "IT - Frontend React/Vue"),
    ("iOS Swift Developer, Yêu cầu: Swift, Objective-C, SwiftUI, 2 năm.",
     "1 năm Swift, SwiftUI, chưa biết Objective-C.", 60.0, "Medium", "IT - Mobile Flutter/Native"),
    ("DevOps Senior, Kubernetes, AWS, Terraform, 4 năm.",
     "2 năm Docker, CI/CD, Linux. Chưa làm Kubernetes và Terraform.", 40.0, "Low", "IT - DevOps & Cloud"),
    ("Machine Learning Engineer, PyTorch, NLP, MLOps, 3 năm.",
     "1 năm Python Scikit-learn, Pandas. Chưa làm PyTorch và MLOps.", 35.0, "Low", "IT - AI & Data Science"),
    ("Golang Developer, Golang, Gin, PostgreSQL, Docker, 2 năm.",
     "2 năm Golang, Gin framework, PostgreSQL, Docker, REST API.", 88.0, "High", "IT - Backend .NET"),
    ("Golang Developer, Golang, Gin, 2 năm.",
     "Backend Developer 2 năm với Node.js Express. Chưa biết Golang.", 22.0, "Low", "IT - Backend .NET"),
    ("Ruby on Rails Developer, Ruby, Ruby on Rails, PostgreSQL, 2 năm.",
     "2 năm Ruby, Ruby on Rails, PostgreSQL, Git.", 86.0, "High", "IT - Backend .NET"),
    ("Embedded Systems Engineer, C/C++, FreeRTOS, STM32, 2 năm.",
     "2 năm lập trình nhúng C/C++, FreeRTOS, ARM, STM32.", 88.0, "High", "IT - Mobile Flutter/Native"),
    ("Embedded Systems Engineer, C/C++, FreeRTOS, 2 năm.",
     "2 năm lập trình Web C#, .NET. Biết C++ cơ bản từ thời sinh viên.", 25.0, "Low", "IT - Mobile Flutter/Native"),
    ("Business Analyst, Yêu cầu: SQL Server, Jira, UML, Agile, 1 năm.",
     "Business Analyst 1 năm: SQL Server, Jira, UML, quy trình Agile/Scrum.", 85.0, "High", "IT - Business Analyst / PM"),
    ("Business Analyst, Yêu cầu: SQL Server, Jira, Agile, 2 năm.",
     "Sinh viên mới ra trường, biết cơ bản SQL Server, Jira. Chưa có kinh nghiệm.", 40.0, "Low", "IT - Business Analyst / PM"),
    ("Technical Project Manager, Agile, Scrum, Jira, 3 năm quản lý.",
     "3 năm Project Manager, Scrum Master, Agile, Jira, Confluence, quản lý team.", 88.0, "High", "IT - Business Analyst / PM"),
    ("Security Engineer, Penetration Testing, OWASP, Burp Suite, 2 năm.",
     "2 năm Security Engineer: Penetration Testing, OWASP, Burp Suite, Kali Linux.", 90.0, "High", "IT - DevOps & Cloud"),
    ("UI/UX Designer, Figma, Adobe XD, Prototyping, 1 năm.",
     "2 năm UI/UX: Figma, Adobe XD, User Research, Prototyping, Usability Testing.", 90.0, "High", "IT - Business Analyst / PM"),
    ("UI/UX Designer, Figma, Prototyping, 1 năm.",
     "Lập trình viên Frontend React 2 năm. Biết dùng Figma cơ bản.", 42.0, "Low", "IT - Business Analyst / PM"),
]


def load_all_training_data():
    all_samples = list(BENCHMARK_DATA)
    csv_path = os.path.join(os.getcwd(), "ai_training_dataset.csv")
    if os.path.exists(csv_path):
        with open(csv_path, "r", encoding="utf-8-sig") as f:
            reader = csv.DictReader(f)
            for row in reader:
                all_samples.append((
                    row["jd_text"],
                    row["cv_text"],
                    float(row["score_label"]),
                    row["class_label"],
                    row.get("domain", "General")
                ))
    return all_samples


def train_and_save_model():
    t0 = time.time()
    all_data = load_all_training_data()
    total_canonical_skills = len(SKILL_TAXONOMY)
    total_aliases = sum(len(v) for v in SKILL_TAXONOMY.values())

    print("=" * 85)
    print("KHỞI TẠO QUY TRÌNH HUẤN LUYỆN MÔ HÌNH AI SO KHỚP CV ĐA TIÊU CHÍ (JOBMARKET AI)")
    print("=" * 85)
    print(f"1. Quy mô Từ điển Kỹ năng (Skill Taxonomy): {total_canonical_skills} Kỹ năng chuẩn | {total_aliases} Từ khóa/Aliases")
    print(f"2. Tổng quy mô Tập dữ liệu Huấn luyện:       {len(all_data)} cặp JD-CV đa ngành có gán nhãn")

    high_cnt = sum(1 for x in all_data if x[3] == "High")
    med_cnt  = sum(1 for x in all_data if x[3] == "Medium")
    low_cnt  = sum(1 for x in all_data if x[3] == "Low")
    print(f"   - Phân lớp High   (>= 75%): {high_cnt} mẫu ({high_cnt/len(all_data)*100:.1f}%)")
    print(f"   - Phân lớp Medium (45-74%): {med_cnt} mẫu ({med_cnt/len(all_data)*100:.1f}%)")
    print(f"   - Phân lớp Low    (<  45%): {low_cnt} mẫu ({low_cnt/len(all_data)*100:.1f}%)")
    print("-" * 85)

    X_raw     = [(item[0], item[1]) for item in all_data]
    y_scores  = np.array([item[2] for item in all_data], dtype=float)
    y_classes = np.array([item[3] for item in all_data])

    (X_train, X_test,
     y_train_scores, y_test_scores,
     y_train_cls, y_test_cls) = train_test_split(
        X_raw, y_scores, y_classes,
        test_size=0.20, random_state=42, stratify=y_classes
    )
    print(f"3. Chia tập dữ liệu (Stratified 80/20 Split): Train = {len(X_train)} mẫu | Test = {len(X_test)} mẫu")

    extractor = MultiFeatureExtractor()
    extractor.fit(X_train)
    X_train_feat = extractor.transform(X_train)
    X_test_feat  = extractor.transform(X_test)
    X_all_feat   = extractor.transform(X_raw)
    feature_names = ["Skill Ratio", "Matched Count", "Missing Count", "Exp Ratio", "Edu Ratio", "Semantic Cosine"]
    print(f"4. Trích xuất thành công ma trận đặc trưng 6 chiều: X_train={X_train_feat.shape}, X_test={X_test_feat.shape}")
    print("-" * 85)

    # ── MÔ HÌNH 1: RANDOM FOREST REGRESSOR ───────────────────────────────────
    print("\n[MÔ HÌNH 1] RANDOM FOREST REGRESSOR (Dự đoán điểm tương thích liên tục 0 - 100%)")
    regressor = RandomForestRegressor(
        n_estimators=300,
        max_depth=10,
        min_samples_split=3,
        min_samples_leaf=1,
        random_state=42,
        n_jobs=1
    )
    regressor.fit(X_train_feat, y_train_scores)

    pred_train = regressor.predict(X_train_feat)
    pred_test  = regressor.predict(X_test_feat)

    train_mae  = float(mean_absolute_error(y_train_scores, pred_train))
    test_mae   = float(mean_absolute_error(y_test_scores, pred_test))
    train_rmse = float(np.sqrt(mean_squared_error(y_train_scores, pred_train)))
    test_rmse  = float(np.sqrt(mean_squared_error(y_test_scores, pred_test)))
    train_r2   = float(r2_score(y_train_scores, pred_train))
    test_r2    = float(r2_score(y_test_scores, pred_test))
    pearson_r  = float(np.corrcoef(y_test_scores, pred_test)[0, 1])

    kf = KFold(n_splits=5, shuffle=True, random_state=42)
    cv_r2_scores  = cross_val_score(regressor, X_all_feat, y_scores, cv=kf, scoring="r2")
    cv_mae_scores = -cross_val_score(regressor, X_all_feat, y_scores, cv=kf, scoring="neg_mean_absolute_error")

    print(f"   + [TẬP TRAIN] MAE = {train_mae:.2f} điểm | RMSE = {train_rmse:.2f} điểm | R² = {train_r2:.4f}")
    print(f"   + [TẬP TEST]  MAE = {test_mae:.2f} điểm | RMSE = {test_rmse:.2f} điểm | R² = {test_r2:.4f} | Pearson r = {pearson_r:.4f}")
    print(f"   + [5-FOLD CV] Mean R² = {cv_r2_scores.mean():.4f} (±{cv_r2_scores.std():.4f}) | Mean MAE = {cv_mae_scores.mean():.2f} điểm")

    print("\n   + Trọng số đóng góp của 6 Đặc trưng (Feature Importance):")
    importances = {}
    for fname, imp in sorted(zip(feature_names, regressor.feature_importances_), key=lambda x: x[1], reverse=True):
        importances[fname] = round(float(imp) * 100, 2)
        print(f"     - {fname:<18}: {imp*100:6.2f}%")

    # ── MÔ HÌNH 2: GRADIENT BOOSTING CLASSIFIER ──────────────────────────────
    print("\n[MÔ HÌNH 2] GRADIENT BOOSTING CLASSIFIER (Phân loại ứng viên: High / Medium / Low)")
    classifier = GradientBoostingClassifier(
        n_estimators=150,
        max_depth=4,
        learning_rate=0.08,
        random_state=42
    )
    classifier.fit(X_train_feat, y_train_cls)

    pred_train_cls = classifier.predict(X_train_feat)
    pred_test_cls  = classifier.predict(X_test_feat)

    train_acc = float(accuracy_score(y_train_cls, pred_train_cls) * 100)
    test_acc  = float(accuracy_score(y_test_cls, pred_test_cls) * 100)
    prec_w, rec_w, f1_w, _ = precision_recall_fscore_support(y_test_cls, pred_test_cls, average="weighted")

    skf = StratifiedKFold(n_splits=5, shuffle=True, random_state=42)
    cv_acc_scores = cross_val_score(classifier, X_all_feat, y_classes, cv=skf, scoring="accuracy") * 100

    print(f"   + [TẬP TRAIN] Accuracy = {train_acc:.2f}%")
    print(f"   + [TẬP TEST]  Accuracy = {test_acc:.2f}% | Precision = {prec_w*100:.2f}% | Recall = {rec_w*100:.2f}% | F1-Score = {f1_w*100:.2f}%")
    print(f"   + [5-FOLD CV] Mean Accuracy = {cv_acc_scores.mean():.2f}% (±{cv_acc_scores.std():.2f}%)")

    labels_order = ["High", "Medium", "Low"]
    cm = confusion_matrix(y_test_cls, pred_test_cls, labels=labels_order)
    print("\n   + Báo cáo phân loại chi tiết trên tập Test (Classification Report):")
    print(classification_report(y_test_cls, pred_test_cls, labels=labels_order, target_names=labels_order, digits=4))
    print("   + Ma trận nhầm lẫn (Confusion Matrix - Hàng: Thực tế | Cột: Dự đoán [High, Medium, Low]):")
    print(cm)

    elapsed = round(time.time() - t0, 2)

    # Lưu mô hình .pkl
    metrics_summary = {
        "total_canonical_skills": total_canonical_skills,
        "total_skill_aliases": total_aliases,
        "dataset_total_samples": len(all_data),
        "train_samples": len(X_train),
        "test_samples": len(X_test),
        "class_distribution": {"High": high_cnt, "Medium": med_cnt, "Low": low_cnt},
        "regression_metrics": {
            "train_mae": round(train_mae, 2),
            "test_mae": round(test_mae, 2),
            "train_rmse": round(train_rmse, 2),
            "test_rmse": round(test_rmse, 2),
            "train_r2": round(train_r2, 4),
            "test_r2": round(test_r2, 4),
            "test_pearson_r": round(pearson_r, 4),
            "cv_5fold_r2_mean": round(float(cv_r2_scores.mean()), 4),
            "cv_5fold_r2_std": round(float(cv_r2_scores.std()), 4),
            "cv_5fold_mae_mean": round(float(cv_mae_scores.mean()), 2)
        },
        "classification_metrics": {
            "train_accuracy_pct": round(train_acc, 2),
            "test_accuracy_pct": round(test_acc, 2),
            "test_precision_pct": round(float(prec_w * 100), 2),
            "test_recall_pct": round(float(rec_w * 100), 2),
            "test_f1_score_pct": round(float(f1_w * 100), 2),
            "cv_5fold_accuracy_mean_pct": round(float(cv_acc_scores.mean()), 2),
            "cv_5fold_accuracy_std_pct": round(float(cv_acc_scores.std()), 2),
            "confusion_matrix_labels": labels_order,
            "confusion_matrix": cm.tolist()
        },
        "feature_importances_pct": importances,
        "training_time_seconds": elapsed
    }

    model_artifacts = {
        "feature_extractor": extractor,
        "regressor_model":   regressor,
        "classifier_model":  classifier,
        "feature_names":     feature_names,
        "metadata": {
            "author":        "Võ Tuấn Việt - MSSV: 2224801030324",
            "model_type":    "Random Forest Regressor (300 trees) + Gradient Boosting Classifier (150 trees)",
            "training_size": len(X_train),
            "test_size":     len(X_test),
            "total_skills":  total_canonical_skills,
            "metrics":       metrics_summary,
            "offline_mode":  True,
        }
    }

    model_path = os.path.join(os.getcwd(), "job_matcher_model.pkl")
    with open(model_path, "wb") as f:
        pickle.dump(model_artifacts, f)

    metrics_path = os.path.join(os.getcwd(), "ai_training_metrics.json")
    with open(metrics_path, "w", encoding="utf-8") as f:
        json.dump(metrics_summary, f, ensure_ascii=False, indent=2)

    print("\n" + "=" * 85)
    print(f"-> [HOÀN TẤT] Đã đóng gói mô hình vào: {model_path} ({elapsed}s)")
    print(f"-> [HOÀN TẤT] Đã xuất bảng thông số học thuật vào: {metrics_path}")
    print("=" * 85)


if __name__ == "__main__":
    train_and_save_model()

"""E2E smoke test chạy trên web THẬT (SQL Server thật).
Dùng: python tests_e2e/e2e_smoke.py [--base http://localhost:5199]
Thoát mã 0 = xanh, 1 = có lỗi."""
import argparse
import re
import sys

import requests

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")

ap = argparse.ArgumentParser()
ap.add_argument("--base", default="http://localhost:5199")
BASE = ap.parse_args().base.rstrip("/")

passed, failures = 0, []
ERR_MARKERS = re.compile(
    r"An unhandled exception occurred|DeveloperExceptionPage|InvalidOperationException|SqlException|"
    r"NullReferenceException|CompileException|RazorCompilation|Microsoft\.Data\.SqlClient", re.I)


def new_session():
    s = requests.Session()
    return s


def token_of(html):
    m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html) or \
        re.search(r'value="([^"]+)"[^>]*name="__RequestVerificationToken"', html)
    return m.group(1) if m else None


def record(ok, name, path, msg=""):
    global passed
    if ok:
        passed += 1
        print(f"  ok   [{name}] {path}")
    else:
        failures.append(f"[{name}] {path} -> {msg}")
        print(f"  FAIL [{name}] {path} -> {msg}")


def page(name, s, path, ok=(200,), contains=(), json_prop=None, method="GET", data=None, headers=None):
    try:
        r = s.request(method, BASE + path, allow_redirects=False, timeout=120, data=data, headers=headers)
    except Exception as e:  # noqa: BLE001
        record(False, name, path, f"EXC {e}")
        return None
    bad = None
    if r.status_code not in ok:
        bad = f"HTTP {r.status_code} (mong {ok})"
    elif r.status_code == 200:
        body = r.text
        if "text/html" in r.headers.get("Content-Type", "") and ERR_MARKERS.search(body):
            bad = "Trang chứa dấu hiệu lỗi runtime"
        for c in contains:
            if c not in body:
                bad = f"Thiếu nội dung '{c}'"
                break
        if json_prop and json_prop not in body:
            bad = f"Thiếu '{json_prop}' trong phản hồi"
    record(bad is None, name, path, bad or "")
    return r


def login(path, email, pw="123456"):
    s = new_session()
    r = s.get(BASE + path, timeout=60)
    tok = token_of(r.text)
    p = s.post(BASE + path, data={"Username": email, "Password": pw, "RememberMe": "false",
                                  "__RequestVerificationToken": tok}, allow_redirects=False, timeout=60)
    record(p.status_code == 302, "login", email, f"HTTP {p.status_code}")
    return s


def first(pattern, html):
    m = re.search(pattern, html)
    return m.group(1) if m else None


print("=== 1. KHÁCH ===")
g = new_session()
for p in ["/", "/Job", "/Blog", "/Blog?category=Phỏng vấn", "/Blog?category=Góc chuyên gia", "/CV/Templates",
          "/CompanyDirectory", "/Tool/Salary", "/Tool/Tax", "/Tool/Quiz", "/Employer", "/Account/Login",
          "/Account/Register", "/Account/EmployerLogin", "/Account/EmployerRegister", "/Account/ForgotPassword",
          "/AdminAccount/Login", "/Premium", "/Home/Privacy"]:
    page("guest", g, p)
html = g.get(BASE + "/Job").text
jid = first(r"/Job/Detail/(\d+)", html)
if jid:
    page("guest", g, f"/Job/Detail/{jid}")
pid = first(r"/Blog/Detail/(\d+)", g.get(BASE + "/Blog").text)
if pid:
    page("guest", g, f"/Blog/Detail/{pid}")
cid = first(r"/CompanyDirectory/Detail/(\d+)", g.get(BASE + "/CompanyDirectory").text)
if cid:
    page("guest", g, f"/CompanyDirectory/Detail/{cid}")
for p in ["/CV/Manage", "/Job/Posted", "/Admin", "/Chat", "/Profile", "/CandidateAI"]:
    page("guest-protected", g, p, ok=(302,))

print("=== 2. ỨNG VIÊN ===")
c = login("/Account/Login", "nam.dotnet@gmail.com")
for p in ["/", "/Job", "/CV/Manage", "/CV/Create", "/CV/Create?templateId=2&color=%231e293b&industry=it",
          "/CV/Templates", "/Job/Applied", "/Job/Saved", "/CandidateAI", "/CandidateAI/Top", "/Chat", "/Profile",
          "/Notification", "/CompanyDirectory", "/Blog"]:
    page("candidate", c, p)
for p in ["/Job/Posted", "/Admin", "/Ats/Board/1"]:
    page("candidate-forbidden", c, p, ok=(302, 403))
page("candidate", c, "/Chat/UnreadCount", json_prop="count")
page("candidate", c, "/Notification/GetNotifications", json_prop="success")
page("candidate", c, "/CV/GetMyResumes", json_prop="success")
page("candidate", c, "/CandidateAI/TopJson")
page("candidate", c, "/Ats/MyInterviews")
mng = c.get(BASE + "/CV/Manage").text
rid = first(r"/CV/Create/?\?id=(\d+)", mng) or first(r"cv-card-(\d+)", mng) or first(r"/CV/Create/(\d+)", mng)
if rid:
    page("candidate", c, f"/CV/Create?id={rid}")
    page("candidate", c, f"/CV/View/{rid}")
    page("candidate", c, f"/CandidateAI/HealthJson?resumeId={rid}")
else:
    print("  (không tìm thấy CV của ứng viên này)")

print("=== 3. NHÀ TUYỂN DỤNG ===")
e = login("/Account/EmployerLogin", "hr@viettel.com.vn")
for p in ["/Employer", "/Job/Posted", "/Job/Create", "/Company/Profile", "/Chat", "/Profile", "/Notification",
          "/CompanyDirectory"]:
    page("employer", e, p)
for p in ["/CV/Manage", "/Admin", "/CandidateAI"]:
    page("employer-forbidden", e, p, ok=(302, 403))
posted = e.get(BASE + "/Job/Posted").text
mj = first(r"/Ats/Board/(\d+)", posted) or first(r"/Job/(?:Manage|Applicants|Edit)/(\d+)", posted)
if mj:
    for p in [f"/Ats/Board/{mj}", f"/Job/Applicants/{mj}", f"/Job/Manage/{mj}", f"/Job/Edit/{mj}",
              f"/Ats/Export/{mj}?format=csv", f"/Ats/Export/{mj}?format=xlsx", "/Ats/DashboardData"]:
        page("employer", e, p)
    bh = e.get(BASE + f"/Ats/Board/{mj}").text
    ids = list(dict.fromkeys(re.findall(r'data-(?:app(?:lication)?-?)?id="(\d+)"', bh)))[:3]
    if len(ids) >= 2:
        page("employer", e, f"/Ats/Compare?jobId={mj}&ids={','.join(ids)}")
    else:
        page("employer", e, f"/Ats/Compare?jobId={mj}", ok=(200, 302))
else:
    print("  (HR này chưa có tin tuyển dụng)")
page("employer", e, "/Chat/UnreadCount", json_prop="count")

print("=== 4. ADMIN ===")
a = login("/AdminAccount/Login", "admin@jobmarket.com")
for p in ["/Admin", "/AdminUser", "/AdminJob", "/AdminReport", "/AdminCompany", "/AdminRevenue",
          "/AdminRevenue/Transactions", "/AdminRevenue/Plans", "/AdminBanner", "/AdminPartner", "/AdminBlog",
          "/AdminBlog/Create", "/AdminMarketing", "/AdminAudit", "/AdminReview"]:
    page("admin", a, p)
for p in ["/AdminExport", "/AdminExport/Revenue", "/AdminExport/Users", "/AdminAudit/Export"]:
    page("admin-export", a, p, ok=(200,))
for p in ["/Job/Posted", "/CV/Manage"]:
    page("admin-forbidden", a, p, ok=(302, 403))

print("=== 5. LUỒNG GHI DỮ LIỆU (CSRF + CRUD) ===")


def xsrf(s):
    return s.cookies.get("XSRF-TOKEN")


def post(name, s, path, ok=(200,), data=None, json_body=None, with_token=True, prop=None):
    h = {"X-Requested-With": "XMLHttpRequest"}
    if with_token and xsrf(s):
        h["RequestVerificationToken"] = xsrf(s)
    try:
        r = s.post(BASE + path, data=data, json=json_body, headers=h, allow_redirects=False, timeout=120)
    except Exception as ex:  # noqa: BLE001
        record(False, name, "POST " + path, f"EXC {ex}")
        return None
    bad = None if r.status_code in ok else f"HTTP {r.status_code} (mong {ok})"
    if not bad and prop and prop not in r.text:
        bad = f"Thiếu '{prop}'"
    record(bad is None, name, "POST " + path, bad or "")
    return r


c.get(BASE + "/Job")  # đảm bảo có cookie XSRF-TOKEN
if jid:
    post("csrf", c, f"/Job/ToggleSave", ok=(400, 403, 302), data={"id": jid}, with_token=False)
    r1 = post("write", c, "/Job/ToggleSave", data={"id": jid}, prop="success")
    post("write", c, "/Job/ToggleSave", data={"id": jid}, prop="success")  # bỏ lưu lại, trả về trạng thái ban đầu
cv = post("write", c, "/CV/Save", json_body={"Id": 0, "Title": "E2E CV tự động", "HtmlContent": "<div class='cv-saved-state'><h1>E2E</h1><script>alert(1)</script></div>"}, prop="success")
new_cv = None
if cv is not None and cv.status_code == 200:
    try:
        j = cv.json()
        new_cv = j.get("id")
        record(bool(j.get("success")) and bool(new_cv), "write", "CV/Save trả về id", str(j))
    except Exception as ex:  # noqa: BLE001
        record(False, "write", "CV/Save JSON", str(ex))
if new_cv:
    v = page("write", c, f"/CV/View/{new_cv}")
    if v is not None and v.status_code == 200:
        record("<script>alert(1)</script>" not in v.text, "xss", f"/CV/View/{new_cv} đã lọc <script>", "Script chưa bị lọc")
    post("write", c, f"/CV/Delete/{new_cv}", prop="success")
page("negative", c, "/CV/View/99999999", ok=(404, 403, 302))
page("negative", c, "/Job/Detail/99999999", ok=(404, 302))
page("negative", e, "/Ats/Board/99999999", ok=(404, 403, 302))
post("negative", e, "/Ats/Move", ok=(400, 403, 404, 200), data={"applicationId": 99999999, "status": "Reviewed"})
post("csrf", e, "/Ats/Move", ok=(400, 403, 302), data={"applicationId": 1, "status": "Reviewed"}, with_token=False)

print("\n=============== TỔNG KẾT E2E ===============")
print(f"Đạt: {passed}   Lỗi: {len(failures)}")
for f in failures:
    print(" -", f)
print("KẾT QUẢ:", "XANH" if not failures else "ĐỎ")
sys.exit(1 if failures else 0)



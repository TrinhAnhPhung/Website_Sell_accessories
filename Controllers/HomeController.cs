using Microsoft.AspNetCore.Mvc;
using SportsStore.Models;
using System.Security.Cryptography;
using System.Text;

namespace SportsStore.Controllers
{
    public class HomeController : Controller
    {
        // 1. KHÔNG dùng "new", chỉ khai báo một biến private readonly
        private readonly DB_Entities _db;

        // 2. Thêm CONSTRUCTOR để hệ thống "tiêm" DbContext vào
        public HomeController(DB_Entities db)
        {
            _db = db; // Gán DbContext được cung cấp vào biến _db
        }

        public ActionResult Index()
        {
            if (HttpContext.Session.GetString("idUser") != null)
            {
                return View();
            }
            else
            {
                return RedirectToAction("Login");
            }
        }

        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(Users _user)
        {
            if (ModelState.IsValid)
            {
                var check = _db.Users.FirstOrDefault(s => s.email == _user.email);
                if (check == null)
                {
                    _user.password = GetMD5(_user.password);
                    // 3. XÓA BỎ dòng code cũ không tương thích
                    // _db.Configuration.ValidateOnSaveEnabled = false; 
                    _db.Users.Add(_user);
                    _db.SaveChanges();
                    return RedirectToAction("Index");
                }
                else
                {
                    ViewBag.error = "Email already exists";
                    return View();
                }
            }
            return View();
        }

        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password)
        {
            if (ModelState.IsValid)
            {
                var f_password = GetMD5(password);
                var user = _db.Users.FirstOrDefault(s => s.email.Equals(email) && s.password.Equals(f_password));
                if (user != null)
                {
                    HttpContext.Session.SetString("FullName", user.FirstName + " " + user.LastName);
                    HttpContext.Session.SetString("Email", user.email);
                    HttpContext.Session.SetInt32("idUser", user.idUser);
                    return RedirectToAction("Index");
                }
                else
                {
                    ViewBag.error = "Login failed";
                    return RedirectToAction("Login");
                }
            }
            return View();
        }

        public ActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        public static string GetMD5(string str)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] fromData = Encoding.UTF8.GetBytes(str);
                byte[] targetData = md5.ComputeHash(fromData);
                return BitConverter.ToString(targetData).Replace("-", "").ToLower();
            }
        }


        public ActionResult Ads()
        {
            return View();
        }




    }
}
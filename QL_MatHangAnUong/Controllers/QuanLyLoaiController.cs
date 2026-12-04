using System.Linq;
using System.Web.Mvc;
using QL_MatHangAnUong.Filters;
using QL_MatHangAnUong.Models;
using QL_MatHangAnUong.Helpers;

namespace QL_MatHangAnUong.Controllers
{
    /// <summary>
    /// [NGƯỜI BÁN] Quản lý loại sản phẩm — rubric mục 8 (thêm, xóa, sửa, hiển thị).
    /// </summary>
    [KiemTraNguoiBan]
    public class QuanLyLoaiController : BaseController
    {
        // GET: /QuanLyLoai
        public ActionResult Index()
        {
            var ds = db.LoaiSanPhams.OrderBy(l => l.ThuTu).ToList();

            ViewBag.SoSanPham = ds.ToDictionary(l => l.MaLoai, l => db.SanPhams.Count(s => s.MaLoai == l.MaLoai));
            ViewBag.Title = Ngu.S("SellerLoai_Title");

            return View(ds);
        }

        // GET: /QuanLyLoai/Them
        public ActionResult Them()
        {
            ViewBag.Title = Ngu.S("SellerLoai_ThemTitle");
            return View(new LoaiSanPham { HienThi = true, ThuTu = db.LoaiSanPhams.Count() + 1 });
        }

        // POST: /QuanLyLoai/Them
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Them(LoaiSanPham loai)
        {
            if (loai == null)
            {
                loai = new LoaiSanPham();
                ModelState.AddModelError("", Ngu.S("Loai_DuLieuSai"));
            }

            loai.MaLoai = 0;
            KiemTraTrungTen(loai);
            KiemTraDuLieu(loai);

            if (!ModelState.IsValid)
            {
                ViewBag.Title = Ngu.S("SellerLoai_ThemTitle");
                return View(loai);
            }

            loai.TenLoai = loai.TenLoai.Trim();
            db.LoaiSanPhams.Add(loai);
            db.SaveChanges();
            ThongBao(string.Format(Ngu.S("SellerLoai_DaThemFormat"), loai.TenLoai));
            return RedirectToAction("Index");
        }

        // GET: /QuanLyLoai/Sua/2
        public ActionResult Sua(int id)
        {
            var loai = db.LoaiSanPhams.Find(id);
            if (loai == null) return HttpNotFound(Ngu.S("SellerLoai_KhongTimThay"));

            ViewBag.Title = Ngu.S("SellerLoai_SuaTitle");
            return View(loai);
        }

        // POST: /QuanLyLoai/Sua/2
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Sua(LoaiSanPham loai)
        {
            if (loai == null)
            {
                loai = new LoaiSanPham();
                ModelState.AddModelError("", Ngu.S("Loai_DuLieuSai"));
            }

            KiemTraTrungTen(loai);
            KiemTraDuLieu(loai);

            if (!ModelState.IsValid)
            {
                ViewBag.Title = Ngu.S("SellerLoai_SuaTitle");
                return View(loai);
            }

            loai.TenLoai = loai.TenLoai.Trim();
            var loaiTrongDb = db.LoaiSanPhams.Find(loai.MaLoai);
            if (loaiTrongDb == null)
                return HttpNotFound(Ngu.S("SellerLoai_KhongTimThaySuaCanXoa"));

            loaiTrongDb.TenLoai = loai.TenLoai;
            loaiTrongDb.MoTa = loai.MoTa;
            loaiTrongDb.HinhAnh = loai.HinhAnh;
            loaiTrongDb.HienThi = loai.HienThi;
            loaiTrongDb.ThuTu = loai.ThuTu;
            db.SaveChanges();

            ThongBao(string.Format(Ngu.S("SellerLoai_DaCapNhatFormat"), loai.TenLoai));
            return RedirectToAction("Index");
        }

        // GET: /QuanLyLoai/Xoa/2
        public ActionResult Xoa(int id)
        {
            var loai = db.LoaiSanPhams.Find(id);
            if (loai == null) return HttpNotFound(Ngu.S("SellerLoai_KhongTimThay"));

            ViewBag.SoSanPham = db.SanPhams.Count(s => s.MaLoai == id);
            ViewBag.Title = Ngu.S("SellerLoai_XoaTitle");
            return View(loai);
        }

        // POST: /QuanLyLoai/XacNhanXoa/2
        [HttpPost, ActionName("XacNhanXoa")]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanXoa(int id)
        {
            var loai = db.LoaiSanPhams.Find(id);
            if (loai == null)
            {
                ThongBao(Ngu.S("Loai_KhongTimThay"), "danger");
                return RedirectToAction("Index");
            }

            if (db.SanPhams.Any(s => s.MaLoai == id))
            {
                ThongBao(string.Format(Ngu.S("Loai_ConSanPhamFormat"), loai.TenLoai), "danger");
                return RedirectToAction("Index");
            }

            db.LoaiSanPhams.Remove(loai);
            db.SaveChanges();
            ThongBao(Ngu.S("SellerLoai_DaXoa"), "info");
            return RedirectToAction("Index");
        }

        private void KiemTraTrungTen(LoaiSanPham loai)
        {
            if (loai == null) return;
            if (string.IsNullOrWhiteSpace(loai.TenLoai)) return;

            string tenLoai = loai.TenLoai.Trim().ToLower();
            bool trung = db.LoaiSanPhams.Any(l =>
                l.MaLoai != loai.MaLoai && l.TenLoai.Trim().ToLower() == tenLoai);

            if (trung) ModelState.AddModelError("TenLoai", Ngu.S("SellerLoai_TrungTen"));
        }

        private void KiemTraDuLieu(LoaiSanPham loai)
        {
            if (loai == null) return;

            if (string.IsNullOrWhiteSpace(loai.TenLoai))
                ModelState.AddModelError("TenLoai", Ngu.S("Loai_ThieuTen"));
            else if (loai.TenLoai.Trim().Length > 100)
                ModelState.AddModelError("TenLoai", Ngu.S("Loai_TenDai"));

            if (loai.MoTa != null && loai.MoTa.Length > 500)
                ModelState.AddModelError("MoTa", Ngu.S("Loai_MoTaDai"));
            if (loai.HinhAnh != null && loai.HinhAnh.Length > 500)
                ModelState.AddModelError("HinhAnh", Ngu.S("Loai_LinkAnhDai"));
            if (loai.ThuTu < 0)
                ModelState.AddModelError("ThuTu", Ngu.S("Loai_ThuTuAm"));
        }
    }
}

using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using QL_MatHangAnUong.Filters;
using QL_MatHangAnUong.Models;
using QL_MatHangAnUong.Helpers;

namespace QL_MatHangAnUong.Controllers
{
    /// <summary>
    /// [NGUOI BAN] Quan ly va cap nhat don hang - rubric muc 7.1.
    /// </summary>
    [KiemTraNguoiBan]
    public class QuanLyDonHangController : BaseController
    {
        // GET: /QuanLyDonHang
        public ActionResult Index(string trangThai, string tuKhoa, DateTime? tuNgay, DateTime? denNgay, int trang = 1)
        {
            // Filter trong DB thay vi load het roi loc trong memory
            var query = db.DonHangs.Include(d => d.NguoiDung).AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "Tat ca")
                query = query.Where(d => d.TrangThai == trangThai);

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string tk = tuKhoa.Trim();
                int maDH;
                bool isMaDH = int.TryParse(tk, out maDH);
                if (isMaDH)
                    query = query.Where(d => d.MaDH == maDH
                                          || (d.TenNguoiNhan != null && d.TenNguoiNhan.Contains(tk))
                                          || (d.DienThoai != null && d.DienThoai.Contains(tk)));
                else
                    query = query.Where(d => (d.TenNguoiNhan != null && d.TenNguoiNhan.Contains(tk))
                                          || (d.DienThoai != null && d.DienThoai.Contains(tk)));
            }

            if (tuNgay.HasValue)
            {
                DateTime start = tuNgay.Value.Date;
                query = query.Where(d => d.NgayDat >= start);
            }

            if (denNgay.HasValue)
            {
                DateTime end = denNgay.Value.Date.AddDays(1);
                query = query.Where(d => d.NgayDat < end);
            }

            // 10 đơn / trang, phân trang trong SQL
            var ds = PhanTrang(query.OrderByDescending(d => d.NgayDat), trang, 10);

            // So lieu nhanh hien thi o dau trang
            ViewBag.SoChoXacNhan = db.DonHangs.Count(d => d.TrangThai == DonHang.ChoXacNhan);
            ViewBag.SoDangGiao   = db.DonHangs.Count(d => d.TrangThai == DonHang.DangGiao);
            ViewBag.SoHoanThanh  = db.DonHangs.Count(d => d.TrangThai == DonHang.HoanThanh);
            ViewBag.SoDaHuy      = db.DonHangs.Count(d => d.TrangThai == DonHang.DaHuy);

            // Don quan dang no tien khach (huy don da tra, chuyen thua, chuyen thieu...)
            ViewBag.DonCanHoan = db.DonHangs.Where(d => d.SoTienCanHoan > 0)
                                            .OrderBy(d => d.MaDH).Select(d => d.MaDH).ToList();

            ViewBag.TrangThaiDangChon = trangThai ?? "Tat ca";
            ViewBag.TuKhoa  = tuKhoa;
            ViewBag.TuNgay  = tuNgay;
            ViewBag.DenNgay = denNgay;
            ViewBag.Title   = Ngu.S("Seller_QuanLyDonHang");

            return View(ds);
        }

        // GET: /QuanLyDonHang/ChiTiet/1001
        public ActionResult ChiTiet(int id)
        {
            var dh = db.DonHangs
                .Include(d => d.NguoiDung)
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefault(d => d.MaDH == id);
            if (dh == null) return HttpNotFound(Ngu.S("Order_KhongTimThayDonHang"));

            ViewBag.Title = string.Format(Ngu.S("Order_DonFormat"), dh.MaDH);
            return View(dh);
        }

        /// <summary>Cap nhat trang thai don theo luong xu ly cua quan.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThai(int id, string trangThai, string quayVe)
        {
            var dh = db.DonHangs.Find(id);
            if (dh == null) return HttpNotFound(Ngu.S("Order_KhongTimThayDonHang"));

            if (!DonHang.CacTrangThai.Contains(trangThai))
            {
                ThongBao(Ngu.S("SellerOrder_TrangThaiKhongHopLe"), "danger");
                return RedirectToAction("Index");
            }

            // Quy tac nghiep vu: don da hoan thanh hoac da huy thi khong doi trang thai nua
            if (dh.TrangThai == DonHang.HoanThanh || dh.TrangThai == DonHang.DaHuy)
            {
                ThongBao(string.Format(Ngu.S("SellerOrder_KhongTheDoiTiepFormat"),
                    dh.MaDH, dh.TenTrangThai), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }

            // [NGHIEP VU] Chi di toi theo luong xu ly; don cho chuyen khoan chi huy duoc
            if (!dh.TrangThaiCoTheChon.Contains(trangThai))
            {
                ThongBao(Ngu.S(dh.TrangThai == DonHang.ChoThanhToan
                    ? "Pay_ChiDuocHuy" : "SellerOrder_KhongDuocDiLui"), "warning");
                return RedirectToAction("ChiTiet", new { id = id });
            }

            if (trangThai == dh.TrangThai) return QuayVe(id, quayVe);

            if (dh.TrangThai == DonHang.ChoThanhToan)
            {
                // Hoi SePay lan cuoi: tien da vao du thi xac nhan thay vi huy
                if (XuLyDonHang.HuyDonCho(id) == KetQuaThanhToan.DaThanhToan)
                {
                    ThongBao(string.Format(Ngu.S("Pay_VuaNhanTienFormat"), id), "warning");
                    return QuayVe(id, quayVe);
                }
            }
            else if (!XuLyDonHang.DoiTrangThai(id, dh.TrangThai, trangThai))
            {
                ThongBao(string.Format(Ngu.S("SellerOrder_DonVuaThayDoiFormat"), id), "warning");
                return QuayVe(id, quayVe);
            }

            db.Entry(dh).Reload();
            if (dh.TrangThai == DonHang.DaHuy && dh.SoTienCanHoan > 0)
                ThongBao(string.Format(Ngu.S("Pay_DaHuyCanHoanFormat"), id, DinhDang.Tien(dh.SoTienCanHoan)), "warning");
            else
                ThongBao(string.Format(Ngu.S("SellerOrder_DaChuyenSangFormat"), id, Ngu.TrangThai(trangThai)));

            return QuayVe(id, quayVe);
        }

        /// <summary>Nguoi ban da chuyen tien tra lai khach (lam tay ben ngoai web).</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DaHoanTien(int id)
        {
            if (XuLyDonHang.GhiNhanDaHoanTien(id))
                ThongBao(string.Format(Ngu.S("Pay_DaGhiNhanHoanFormat"), id));
            return RedirectToAction("ChiTiet", new { id = id });
        }

        /// <summary>Don chuyen khoan da huy: hoi SePay xem tien co den muon khong.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KiemTraTienMuon(int id)
        {
            var soTien = XuLyDonHang.TimTienDenMuon(id);
            if (soTien == null)
                ThongBao(Ngu.S("Pay_KhongKiemTraDuoc"), "danger");
            else if (soTien.Value > 0)
                ThongBao(string.Format(Ngu.S("Pay_TimThayTienFormat"), DinhDang.Tien(soTien.Value)), "warning");
            else
                ThongBao(Ngu.S("Pay_ChuaThayTien"), "info");
            return RedirectToAction("ChiTiet", new { id = id });
        }

        private ActionResult QuayVe(int id, string quayVe)
        {
            if (quayVe == "chitiet") return RedirectToAction("ChiTiet", new { id = id });
            return RedirectToAction("Index");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Newtonsoft.Json;

namespace QL_MatHangAnUong.Helpers
{
    /// <summary>Một giao dịch trong danh sách GET /v2/transactions của SePay.</summary>
    public class GiaoDichSePay
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("transaction_date")]
        public string NgayGiaoDich { get; set; }

        [JsonProperty("account_number")]
        public string SoTaiKhoan { get; set; }

        [JsonProperty("va")]
        public string TaiKhoanAo { get; set; }

        [JsonProperty("transfer_type")]
        public string Loai { get; set; }

        [JsonProperty("amount_in")]
        public decimal? TienVao { get; set; }

        [JsonProperty("transaction_content")]
        public string NoiDung { get; set; }
    }

    /// <summary>
    /// Gọi API SePay và tạo ảnh QR. Web chạy trên máy nên không nhận được webhook, vì vậy tự hỏi API.
    /// Cấu hình trong Secrets.config: SePayApiToken, SePaySoTaiKhoan, SePayNganHang (MBBank / ACB);
    /// tùy chọn SePayChuTaiKhoan, SePayApiUrl (đổi sang địa chỉ sandbox khi dùng token test).
    /// </summary>
    public static class SePay
    {
        private const string ApiMacDinh = "https://userapi.sepay.vn/v2";

        // SePay cho tối đa 3 lượt gọi/giây mỗi IP
        private const int KhoangCachGoiMs = 400;
        private static readonly object KhoaGoi = new object();
        private static DateTime _lanGoiCuoi = DateTime.MinValue;

        private static string Lay(string khoa)
        {
            return (ConfigurationManager.AppSettings[khoa] ?? "").Trim();
        }

        public static string SoTaiKhoan => Lay("SePaySoTaiKhoan");
        public static string NganHang => Lay("SePayNganHang");
        public static string ChuTaiKhoan => Lay("SePayChuTaiKhoan");

        public static bool DaCauHinh()
        {
            return Lay("SePayApiToken") != "" && SoTaiKhoan != "" && NganHang != "";
        }

        public static string AnhQR(decimal soTien, string noiDung)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "https://vietqr.app/img?acc={0}&bank={1}&amount={2:0}&des={3}&template=compact",
                Uri.EscapeDataString(SoTaiKhoan), Uri.EscapeDataString(NganHang),
                soTien, Uri.EscapeDataString(noiDung));
        }

        /// <summary>
        /// Các giao dịch tiền vào đúng tài khoản, đúng nội dung, phát sinh sau khi đặt đơn
        /// (đủ tiền hay chưa do nơi gọi tính). Ném exception nếu không hỏi được SePay.
        /// </summary>
        public static List<GiaoDichSePay> TimGiaoDich(string noiDung, DateTime datLuc)
        {
            // Giờ giao dịch của SePay là giờ Việt Nam; trừ hao 5 phút lệch đồng hồ
            DateTime tuLuc = datLuc.ToUniversalTime().AddHours(7).AddMinutes(-5);
            // "SC104" không được khớp với "SC1041"
            var mau = new Regex(Regex.Escape(noiDung) + @"(?!\d)", RegexOptions.IgnoreCase);

            return LayGiaoDichTienVao(noiDung).Where(g =>
                !string.IsNullOrEmpty(g.Id)
                && g.Loai == "in"
                && g.TienVao > 0
                && (g.SoTaiKhoan == SoTaiKhoan || g.TaiKhoanAo == SoTaiKhoan)
                && mau.IsMatch(g.NoiDung ?? "")
                && SauThoiDiem(g.NgayGiaoDich, tuLuc)).ToList();
        }

        private static bool SauThoiDiem(string ngayGiaoDich, DateTime tuLuc)
        {
            DateTime ngay;
            return DateTime.TryParse(ngayGiaoDich, CultureInfo.InvariantCulture, DateTimeStyles.None, out ngay)
                   && ngay >= tuLuc;
        }

        private static List<GiaoDichSePay> LayGiaoDichTienVao(string noiDung)
        {
            string api = Lay("SePayApiUrl");
            if (api == "") api = ApiMacDinh;
            string url = api.TrimEnd('/') + "/transactions?transfer_type=in&per_page=100&transaction_content="
                         + Uri.EscapeDataString(noiDung);

            ChoDenLuotGoi();
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var yeuCau = (HttpWebRequest)WebRequest.Create(url);
            yeuCau.Headers[HttpRequestHeader.Authorization] = "Bearer " + Lay("SePayApiToken");
            yeuCau.Accept = "application/json";
            yeuCau.Timeout = 8000;
            yeuCau.ReadWriteTimeout = 8000;

            using (var phanHoi = yeuCau.GetResponse())
            using (var doc = new StreamReader(phanHoi.GetResponseStream(), Encoding.UTF8))
            {
                var ketQua = JsonConvert.DeserializeObject<DanhSachGiaoDich>(doc.ReadToEnd(),
                    new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
                if (ketQua == null || ketQua.DuLieu == null)
                    throw new InvalidDataException("SePay trả về dữ liệu không đúng định dạng.");
                return ketQua.DuLieu;
            }
        }

        private static void ChoDenLuotGoi()
        {
            lock (KhoaGoi)
            {
                var cho = _lanGoiCuoi.AddMilliseconds(KhoangCachGoiMs) - DateTime.UtcNow;
                if (cho > TimeSpan.Zero) Thread.Sleep(cho);
                _lanGoiCuoi = DateTime.UtcNow;
            }
        }

        private class DanhSachGiaoDich
        {
            [JsonProperty("data")]
            public List<GiaoDichSePay> DuLieu { get; set; }
        }
    }
}

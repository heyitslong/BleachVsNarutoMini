using System;
using System.Collections.Generic;

namespace BleachVsNarutoMini.Engine
{
    public sealed class ItQuestion
    {
        public string Topic { get; }
        public string Question { get; }
        public string[] Options { get; }
        public int CorrectIndex { get; }

        public ItQuestion(string topic, string question, string[] options, int correctIndex)
        {
            Topic = topic;
            Question = question;
            Options = options;
            CorrectIndex = correctIndex;
        }
    }

    public static class ItQuestionBank
    {
        private static readonly List<ItQuestion> AllQuestions = new()
        {
            // --- OOP (Lập trình hướng đối tượng) ---
            new("OOP", "Tính chất nào của OOP cho phép lớp con dùng lại thuộc tính và phương thức của lớp cha?",
                new[] { "Tính đóng gói (Encapsulation)", "Tính kế thừa (Inheritance)", "Tính đa hình (Polymorphism)", "Tính trừu tượng (Abstraction)" }, 1),

            new("OOP", "Từ khóa nào dùng để ngăn không cho một class khác kế thừa nó trong C# / Java?",
                new[] { "static", "abstract", "sealed / final", "virtual" }, 2),

            new("OOP", "Tính đóng gói (Encapsulation) thường được thực hiện bằng cách nào?",
                new[] { "Đặt field là private và truy cập qua getter/setter", "Khai báo mọi biến là public", "Dùng nhiều vòng lặp lồng nhau", "Xóa bỏ constructor của lớp" }, 0),

            new("OOP", "Nạp chồng phương thức (Overloading) khác ghi đè (Overriding) ở điểm nào?",
                new[] { "Cùng tên hàm nhưng khác danh sách tham số", "Chỉ dùng được với kiểu trả về void", "Bắt buộc phải ở 2 file khác nhau", "Không thể dùng trong C#" }, 0),

            new("OOP", "Constructor (hàm khởi tạo) được gọi tự động vào thời điểm nào?",
                new[] { "Khi chương trình kết thúc", "Khi tạo mới một đối tượng bằng từ khóa new", "Khi xóa biến khỏi bộ nhớ", "Khi biên dịch file mã nguồn" }, 1),

            // --- DSA (Cấu trúc dữ liệu & Giải thuật) ---
            new("DSA", "Cấu trúc dữ liệu Ngăn xếp (Stack) hoạt động theo nguyên tắc nào?",
                new[] { "FIFO (Vào trước ra trước)", "LIFO (Vào sau ra trước)", "Truy cập ngẫu nhiên theo chỉ số", "Sắp xếp tăng dần tự động" }, 1),

            new("DSA", "Hàng đợi (Queue) hoạt động theo nguyên tắc nào?",
                new[] { "LIFO (Vào sau ra trước)", "FIFO (Vào trước ra trước)", "Ưu tiên phần tử lớn nhất", "Chỉ thêm và xóa ở giữa" }, 1),

            new("DSA", "Độ phức tạp thời gian trung bình của thuật toán Tìm kiếm nhị phân (Binary Search) là bao nhiêu?",
                new[] { "O(1)", "O(n)", "O(log n)", "O(n²)" }, 2),

            new("DSA", "Thuật toán tìm kiếm nhị phân yêu cầu điều kiện gì ở mảng đầu vào?",
                new[] { "Mảng phải có số phần tử chẵn", "Mảng chỉ chứa số nguyên dương", "Mảng đã được sắp xếp theo thứ tự", "Mảng không có phần tử trùng nhau" }, 2),

            new("DSA", "Độ phức tạp trung bình khi tra cứu một phần tử trong Bảng băm (Hash Table) là gì?",
                new[] { "O(1)", "O(n)", "O(n log n)", "O(2ⁿ)" }, 0),

            // --- Mạng máy tính ---
            new("MẠNG MÁY TÍNH", "Giao thức nào dùng để phân giải tên miền (ví dụ google.com) thành địa chỉ IP?",
                new[] { "DHCP", "DNS", "FTP", "SMTP" }, 1),

            new("MẠNG MÁY TÍNH", "Cổng (Port) mặc định của giao thức HTTPS là số bao nhiêu?",
                new[] { "21", "80", "443", "8080" }, 2),

            new("MẠNG MÁY TÍNH", "Sự khác biệt chính giữa giao thức TCP và UDP là gì?",
                new[] { "TCP truyền tin cậy, có kiểm tra thứ tự; UDP nhanh nhưng không đảm bảo", "UDP chỉ chạy trên mạng LAN", "TCP không cần địa chỉ IP", "UDP mã hóa dữ liệu mạnh hơn TCP" }, 0),

            new("MẠNG MÁY TÍNH", "Lệnh 'ping' trong mạng máy tính sử dụng giao thức nào để kiểm tra kết nối?",
                new[] { "HTTP", "ICMP", "SSH", "ARP" }, 1),

            new("MẠNG MÁY TÍNH", "Mô hình tham chiếu OSI tiêu chuẩn gồm bao nhiêu tầng?",
                new[] { "4 tầng", "5 tầng", "7 tầng", "9 tầng" }, 2),

            // --- Hệ điều hành ---
            new("HỆ ĐIỀU HÀNH", "Tình trạng các tiến trình chờ đợi tài nguyên của nhau vô thời hạn gọi là gì?",
                new[] { "Deadlock (Bế tắc)", "Paging (Phân trang)", "Caching (Bộ nhớ đệm)", "Spooling" }, 0),

            new("HỆ ĐIỀU HÀNH", "Khác biệt cơ bản giữa Process (Tiến trình) và Thread (Luồng) là gì?",
                new[] { "Các Thread trong cùng Process dùng chung vùng nhớ", "Process nhẹ hơn Thread", "Thread không thể chạy song song", "Process không cần CPU để chạy" }, 0),

            new("HỆ ĐIỀU HÀNH", "Bộ nhớ nào bị mất toàn bộ dữ liệu khi tắt nguồn máy tính?",
                new[] { "SSD", "HDD", "RAM", "ROM" }, 2),

            new("HỆ ĐIỀU HÀNH", "Thuật toán điều phối CPU nào cấp cho mỗi tiến trình một khoảng thời gian (time quantum) xoay vòng?",
                new[] { "FCFS", "Round Robin", "SJF", "LIFO" }, 1),

            new("HỆ ĐIỀU HÀNH", "Bộ nhớ ảo (Virtual Memory) cho phép hệ điều hành làm điều gì?",
                new[] { "Chạy chương trình lớn hơn dung lượng RAM vật lý", "Tăng tốc độ xung nhịp CPU lên gấp đôi", "Thay thế hoàn toàn ổ cứng", "Ngắt kết nối Internet tự động" }, 0),

            // --- Cơ sở dữ liệu ---
            new("CƠ SỞ DỮ LIỆU", "Khóa chính (Primary Key) trong bảng quan hệ có đặc điểm gì?",
                new[] { "Có thể chứa nhiều giá trị NULL", "Duy nhất (Unique) và không được NULL", "Bắt buộc phải là kiểu chữ", "Mỗi bảng có thể có 5 khóa chính" }, 1),

            new("CƠ SỞ DỮ LIỆU", "Câu lệnh SQL nào dùng để lọc dữ liệu sau khi đã gom nhóm bằng GROUP BY?",
                new[] { "WHERE", "HAVING", "ORDER BY", "DISTINCT" }, 1),

            new("CƠ SỞ DỮ LIỆU", "Phép nối (JOIN) nào chỉ trả về các bản ghi khớp nhau ở cả hai bảng?",
                new[] { "LEFT JOIN", "RIGHT JOIN", "INNER JOIN", "FULL OUTER JOIN" }, 2),

            new("CƠ SỞ DỮ LIỆU", "Mục đích chính của việc đánh chỉ mục (Index) trong cơ sở dữ liệu là gì?",
                new[] { "Tăng tốc độ truy vấn tìm kiếm dữ liệu", "Giảm dung lượng ổ cứng xuống 0", "Tự động sao lưu dữ liệu lên Cloud", "Mã hóa mật khẩu người dùng" }, 0),

            new("CƠ SỞ DỮ LIỆU", "Chữ 'A' trong bộ tính chất giao dịch ACID của CSDL là viết tắt của từ nào?",
                new[] { "Atomicity (Tính nguyên tố)", "Availability (Tính sẵn sàng)", "Authentication (Xác thực)", "Array (Mảng)" }, 0)
        };

        private static readonly Queue<int> ShuffledIndices = new();
        private static int _lastPickedIndex = -1;

        public static ItQuestion GetNextRandom()
        {
            if (ShuffledIndices.Count == 0)
            {
                var pool = new List<int>(AllQuestions.Count);
                for (int i = 0; i < AllQuestions.Count; i++)
                    pool.Add(i);

                // Xáo trộn Fisher-Yates
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int j = Random.Shared.Next(i + 1);
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }

                // Tránh trùng ngay câu vừa hỏi ở lượt trước
                if (pool.Count > 1 && pool[0] == _lastPickedIndex)
                {
                    (pool[0], pool[^1]) = (pool[^1], pool[0]);
                }

                foreach (int idx in pool)
                    ShuffledIndices.Enqueue(idx);
            }

            int nextIdx = ShuffledIndices.Dequeue();
            _lastPickedIndex = nextIdx;
            return AllQuestions[nextIdx];
        }
    }
}
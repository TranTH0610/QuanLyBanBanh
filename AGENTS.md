# Hướng dẫn làm việc trong repository

## Quy tắc người dùng yêu cầu

- Chỉ thực hiện đúng phạm vi người dùng yêu cầu. Không tự thêm chức năng, chỉnh phần không liên quan hoặc refactor toàn bộ khi chưa được yêu cầu.
- Chỉ mở rộng ở mức tối thiểu cần thiết và trong phạm vi đã được người dùng cho phép; tránh làm lan man. Không coi các yêu cầu chung như “tiếp tục” hoặc “hoàn thành UC” là đồng ý với mọi đề xuất mở rộng trước đó. Phần ngoài sơ đồ hoặc ngoài phạm vi cần sự đồng ý rõ ràng trước khi làm; khi chưa được đồng ý, tiếp tục các phần đã được phép. Kiểm tra và cập nhật tài liệu chỉ giới hạn ở phần bị ảnh hưởng.
- Trước mỗi UC, trình bày các UC liên quan, lớp/phương thức dùng chung và phần bị ảnh hưởng. Chuẩn bị điểm tích hợp cho các UC chưa triển khai để hạn chế sửa lại; không viết trước nghiệp vụ hoặc phương thức rỗng của các UC đó. Hỏi trước khi bổ sung thuộc tính/phương thức ngoài sơ đồ, kể cả phần hỗ trợ kỹ thuật.
- Đặt tên file mới bằng tiếng Việt không dấu, rõ nghĩa và đúng thư mục của từng tầng.
- Giữ thuộc tính và phương thức của mỗi lớp đúng sơ đồ lớp trong tài liệu, cùng một file lớp. Phần xử lý riêng đặt theo tác nhân và UC; Domain và DAL dùng chung, không sao chép theo UC.
- Trước khi triển khai hoặc sửa một UC, đọc cả đặc tả UC, sơ đồ lớp và hình Sequence Diagram tương ứng. Đối chiếu đúng đối tượng tham gia, bên gọi, thứ tự thông điệp, điều kiện/nhánh xử lý và kết quả; không chỉ dựa vào tên phương thức hoặc kiểm tra chức năng đã chạy được. Ghi ánh xạ sequence → lớp/phương thức và kiểm tra đúng các luồng bị ảnh hưởng trước khi báo hoàn thành.
- Quyết định ngày 2026-11-30: khi sequence ghi danh sách/giỏ trống hoặc từ khóa rỗng là “lỗi” nhưng đặc tả UC cho phép trạng thái trống/danh sách mặc định, giữ hành vi theo đặc tả như người dùng đã chốt; vẫn sửa đúng thứ tự và bên gọi. Mâu thuẫn khác chưa được chốt phải hỏi trước khi sửa phần phụ thuộc.
- Trong Domain, đặt thư mục theo tác nhân/nhóm dùng chung rồi đến UC, ví dụ DungChung/UC01_DangNhap và KhachHang/UC02_DangKy. Lớp dùng bởi nhiều UC chỉ có một bản, các UC khác tham chiếu lại; không tách thuộc tính và phương thức sang hai file.
- Chỉ chạy kiểm tra phù hợp với trường hợp và phần mã bị ảnh hưởng. Không mặc định chạy lại toàn bộ bộ kiểm tra.
- Viết clean code, ưu tiên dễ đọc và dễ hiểu. Xuống dòng, thụt lề và tách các khối xử lý hợp lý; không dồn nhiều câu lệnh hoặc cả phương thức vào một dòng.
- Với các lớp Domain C#, ưu tiên thuộc tính tự động get; set;, bỏ biến đệm không cần thiết; tên biến hỗ trợ rõ nghĩa và không có tiền tố _. Viết khối lệnh đầy đủ thay cho cú pháp => để người dùng dễ theo dõi.
- Đặt tên lớp, thuộc tính, biến, tham số và hàm rõ nghĩa, nhất quán, thể hiện đúng mục đích. Tránh tên viết tắt khó hiểu hoặc tên chung chung khi có thể đặt cụ thể hơn.
- Mỗi phương thức cần có chú thích ngắn bằng tiếng Việt giải thích mục đích; giải thích thêm tham số, kết quả hoặc điều kiện quan trọng khi cần. Với C#, ưu tiên XML documentation phù hợp.
- Chú thích các đoạn xử lý khó hiểu, quy tắc nghiệp vụ và lý do lựa chọn cách xử lý. Không dùng chú thích thay cho tên rõ nghĩa hoặc cách tổ chức mã dễ đọc.
- Giữ phương thức tập trung vào một nhiệm vụ, tách các bước xử lý để người đọc dễ theo dõi. Áp dụng các quy tắc này cho mã mới và phần mã được yêu cầu chỉnh sửa.

## Thiết kế và dữ liệu dự án

- Trước khi sửa database hoặc triển khai Domain, DAL, BLL có liên quan, đọc [Docs/DatabaseSchema.md](Docs/DatabaseSchema.md). Đây là file mô tả chuẩn schema và các quyết định người dùng đã chốt; không cần đọc lại toàn bộ mã nguồn để xác định tên bảng, cột, quan hệ.
- Schema gồm 17 bảng và 104 cột. Không tự thêm, đổi tên hoặc bỏ thuộc tính chỉ để thuận tiện cho một UC. Nếu phát hiện mâu thuẫn thiết kế chưa được giải quyết trong file chuẩn, hỏi người dùng trước khi triển khai phần phụ thuộc.
- Web dành cho khách hàng, nhân viên và người giao hàng; Desktop dành cho Admin. Hai giao diện gọi chung BackEnd API. Các lớp Domain và DAL dùng chung, không sao chép theo UC.
- Web có ba trang HTML riêng theo tác nhân: KhachHang/TrangKhachHang.html, NhanVien/TrangNhanVien.html, NguoiGiaoHang/TrangGiaoHang.html. Dùng chung form/API đăng nhập; phiên chỉ trong bộ nhớ của từng tài liệu/tab, không dùng phiên vai trò này để hiện đăng nhập ở trang vai trò khác. Đổi tác nhân bằng liên kết sang trang riêng.
- Thương hiệu do người dùng cung cấp là LÒ VI SÓNG, màu hồng–trắng. Desktop phải dùng C# Windows Forms, không thay bằng Web hoặc WebView. Project hiện tại: FrontEnd/Desktop/LoViSong.Desktop.csproj.
- Trước khi sửa giao diện, đọc Docs/GiaoDien/README.md, Docs/GiaoDien/UseCaseScreenMap.md và design-system/lo-vi-song/MASTER.md. Giao diện hiện dùng dữ liệu mẫu; không coi localStorage hoặc DesignData là cơ chế bảo mật hay thay thế Domain/BLL/DAL.
- Khi sửa schema, cập nhật Docs/DatabaseSchema.md cùng script và kiểm tra liên quan. Script 01 tạo bảng còn thiếu, không tự nâng cấp cấu trúc bảng cũ. Không xóa hoặc reset dữ liệu để xử lý sai lệch mà chưa được người dùng cho phép.
- Mật khẩu SQL Server nằm trong .env cục bộ. Không in mật khẩu, đưa vào tài liệu, mã nguồn hoặc commit.

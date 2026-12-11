# Cảnh sát, quân đội và sự kiện của PitoRealm

## Cảnh sát, quân đội và sửa chữa có vai trò gì

### Kết luận

Cảnh sát và công an là một lực lượng dân sự trong hệ thống, xử lý sự cố bên trong khu phố. Quân đội là lực lượng phòng thủ các mối nguy giả tưởng từ bên ngoài. Đội sửa chữa là lệnh phục hồi công trình do người chơi chi trả trực tiếp và dùng được cả khi thành phố mất dịch vụ.

### Phát hiện có nguồn

- Dev diary của Cities: Skylines II mô tả tầng che phủ tại chỗ của đồn cảnh sát và tầng tuần tra khác, có thể giới hạn xe công vụ theo khu được phân công. Cùng hệ thống đặt cứu hỏa ở một dịch vụ riêng, cho thấy ích lợi của danh mục vai trò đơn giản và phạm vi dễ đọc. [Paradox, City Services](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/city-services-districts-policies) · [Paradox, Traffic AI](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/traffic-ai)
- Desktopia đặt làng pixel dưới màn hình và cho tuyển, nâng cấp lính để bảo vệ làng. Các đợt nguy hiểm tăng khi làng lớn, đồng thời nhà cửa có thể hư hại vì sự cố hoặc kẻ địch. Đây là đối chiếu gần vì cùng ngữ cảnh desktop. [Trang Steam của Desktopia](https://store.steampowered.com/app/2018130/Desktopia_A_Desktop_Village_Simulator/)
- Kingdom Two Crowns có hình thức phòng vệ bằng tuyển người và xây công sự trên một dải pixel ngang. Devlog Conquest mô tả thành quả sụt giảm khi đi vắng, gồm tường sập và mất đơn vị. Phòng vệ được xây tốt giúp còn lại nhiều phần để tiếp tục, phù hợp ý tưởng quay lại khôi phục thành phố. [Kingdom Two Crowns](https://kingdomthegame.com/kingdom-two-crowns/) · [Devlog Conquest Update](https://store.steampowered.com/news/posts/?appids=701160&enddate=1634310001&feed=steam_community_announcements)

### Thiết kế đề xuất

Khi khu số 2 có dân hoạt động, mở danh mục bảo vệ thành phố. Khu 1 không nằm trong danh sách mục tiêu sự cố tấn công trong bản thử, nhưng vẫn mất dịch vụ và hư hại vì thiếu bảo trì. Mỗi khu từ số 2 trở đi có một ô hỗ trợ dân sự và một ô hỗ trợ quân đội. Hai ô này tách khỏi diện tích và tải nhà ở. Một công trình chỉ bảo vệ khu của nó. Các hình xe và đơn vị trên dải phố là hiệu ứng của trạng thái, không mô phỏng đường đi từng người để tính kết quả.

| Mã đề xuất | Công trình | Giá | Điểm đúng vai khi nguyên vẹn và có dịch vụ | Chức năng |
|---|---|---:|---:|---|
| police_post | Đồn cảnh sát khu phố | 1 bạc | 2 dân sự | Tuần tra và xử lý tình huống trong khu |
| police_hq | Trạm cảnh sát trung tâm khu | Thêm 3 bạc sau đồn, tổng 4 bạc | 4 dân sự | Thay tại chỗ, xử lý được tình huống dân sự nặng |
| guard_outpost | Chốt quân đội | 1 bạc | 1 phòng thủ ngoài | Trực khu, dùng được dự trữ phòng vệ |
| guard_barracks | Doanh trại khu | Thêm 2 bạc sau chốt, tổng 3 bạc | 3 phòng thủ ngoài | Thay tại chỗ, giải quyết cảnh báo ngoài mức thấp bằng điểm cơ bản |
| defense_supply | Kiện tiếp tế phòng vệ | 1 đồng | +2 trong một sự cố phòng thủ ngoài | Bỏ vào kho riêng của khu, sức chứa 3, dùng tối đa một kiện mỗi sự cố |

Đồn/chốt gắn sẵn một đội cơ bản. Chi phí duy trì nền vẫn là 1 đồng/72 giờ của khu, không có dòng lương riêng cho từng đơn vị ở bản thử. Chi phí phòng thủ ngoài phát sinh nếu hệ thống cần dùng kiện tiếp tế đã mua. Sự cố dân sự dùng khả năng tuần tra đã đầu tư, không dùng kiện quân đội. Vật tư ở kho khu, không tự đổi bạc/vàng để mua. Nếu lệnh mua vượt sức chứa hoặc số dư thì từ chối toàn bộ. Không cộng điểm đồn ở khu khác hay cộng nhầm quân đội vào sự cố dân sự. Mua đồn, chốt, nâng cấp và nạp vật tư có hiệu lực ngay sau giao dịch đã xác nhận ngoài phiên học, hoặc sau khi phiên kết thúc. Bản cuối có thể có trung tâm cấp cao hơn, nhưng giá cấp cao cần đồng bộ danh mục tổng, không mở một mốc 10 bạc phòng thủ riêng ở đây.

### Khoảng trống

Các game đối chiếu chứng minh mô hình dịch vụ, phòng vệ và suy tàn có tiền lệ. Các mức giá, điểm và diễn biến ở trên là tham số đề xuất cho PitoRealm, chưa phải số liệu đã cân bằng qua chơi thử.

## Sự kiện ngẫu nhiên xảy ra khi nào và kết quả tính ra sao

### Kết luận

Thời điểm đủ điều kiện, loại sự cố và khu đích có thể tạo ngẫu nhiên, sau đó lưu thành một cảnh báo trước 24 giờ. Khoản trừ tài nguyên và mức hư hại do một phép tính có thể xem trước khi sự cố xảy ra, giúp người chơi quyết định chuẩn bị giữa các phiên học.

### Phát hiện có nguồn

- Against the Storm tăng mức Hostility theo quá trình mở rộng và dùng tầng Hostility để bật hoặc tắt các Forest Mysteries. Các hiệu ứng đã tạo được giới thiệu và xuất hiện trong HUD. Bản cập nhật giao diện tách rõ điều kiện kích hoạt theo mùa và Hostility trong tooltip. PitoRealm có thể kế thừa nguyên tắc báo điều kiện và mức rủi ro, còn khoảng 24 giờ là đề xuất mới. [Eremite Games, Hostility và Forest Mysteries](https://eremitegames.com/recipes-cookbook-update/) · [Eremite Games, cách hiện điều kiện kích hoạt](https://eremitegames.com/stormbird-update/)

### Thiết kế đề xuất

Chỉ có tối đa một cảnh báo đang chờ toàn thành phố. Khu đích phải có số thứ tự từ 2, đang hoạt động, có ít nhất một nhà chưa thành phế tích và có mục tiêu hợp lệ trong khu.

| Mã theo thứ tự lấy mẫu | Tên trên HUD | Nhóm xử lý | Điểm nguy cơ T | Trọng số | Mở khi | Số mục tiêu tối đa, phạm vi |
|---|---|---|---:|---:|---|---|
| LOCAL_VANDAL | Phá phách khu phố | Cảnh sát | 2 | 35 | Khu 2 đủ điều kiện | 1 nhà mọi cấp |
| OUTER_PROBE | Bầy robot lạc | Quân đội | 3 | 35 | Khu 2 đủ điều kiện | 2 nhà mọi cấp |
| LOCAL_BREAK | Đợt quấy phá khu dân cư | Cảnh sát | 4 | 15 | Có ít nhất 3 khu đang hoạt động và mục tiêu hợp lệ | 1 nhà mọi cấp |
| OUTER_WAVE | Đoàn robot hoang | Quân đội | 5 | 15 | Có ít nhất 3 khu đang hoạt động và mục tiêu hợp lệ | 2 mục tiêu, nhà mọi cấp hoặc trạm điện/nước đang có |

Các tình huống đều ở dạng hiệu ứng và phép tính của thành phố giả tưởng. Khi khu 2 bắt đầu hoạt động lần đầu, mốc có thể hiện cảnh báo đầu là thời điểm đó +48 giờ + một số nguyên giờ từ 0 đến 48. Sau khi một cảnh báo kết toán, mốc có thể hiện cảnh báo kế tiếp là thời điểm kết toán theo lịch +120 giờ + jitter 0–48 giờ. Khi phát cảnh báo thì đặt giờ sự cố = lúc phát +24 giờ. Hai sự cố cách nhau ít nhất 6 ngày, thường khoảng 7 ngày nếu người chơi vào app đều. Hoãn phát cảnh báo nếu chưa đủ điều kiện hoặc người dùng chưa tương tác lại với PitoRealm. Giao dịch trong app như mở bảng, bắt đầu hoặc hoàn thành phiên đều có thể là điểm kiểm tra. Cảnh báo đã hiện vẫn đến đúng lịch kể cả khi app đóng.

Hàm rút cho bản thử `draw(label) = UInt32BE(SHA256(UTF8(citySeed + "|" + eventSeq + "|" + label))[0..3])`. `citySeed` lưu cố định của thành phố và `eventSeq` bắt đầu tại 1. Dùng `delay` với modulo 49 để rút jitter, `kind` modulo tổng trọng số của các loại đủ điều kiện để chọn loại. Sau khi bỏ loại không có khu hợp lệ, giữ thứ tự hàng của bảng. Dùng `district` modulo số ứng viên đã xếp theo ID để chọn khu có đối tượng cho loại vừa chọn. Chọn danh sách mục tiêu không trùng từ các công trình đã sắp ID, bằng `target:0`, `target:1`, lấy modulo danh sách còn lại sau mỗi lần chọn. Lưu loại, sức đe dọa, khu, thứ tự mục tiêu, thời điểm đã báo, thời điểm đến và dữ liệu phục vụ đối soát. Khi app đóng quá mốc, giữ số thứ tự chưa dùng để cảnh báo đầu sau khi quay lại giữ nguyên lần rút jitter. Khi không còn mục tiêu đã lưu hợp lệ tại giờ kết toán, ghi kết quả hủy sự cố và giữ nguyên vật tư, sau đó chuyển sang đợi cảnh báo tiếp.

Với seed thử `pito-demo`, sự kiện 1 có `draw(delay)=4107584958`, jitter 22 giờ. `draw(kind)=2164855573`, dư 13 khi chia 70, cho LOCAL_VANDAL nếu mới đủ hai khu. Nếu người chơi tương tác tại đúng lúc đủ điều kiện, cảnh báo xuất hiện sau 70 giờ tính từ lúc khu 2 mở, kết toán sau 94 giờ. Lần 2 có jitter 29 giờ và số dư chọn loại 46, cho OUTER_PROBE nếu vẫn mới hai khu. Mốc phát sớm nhất của lần 2 là giờ 243 và kết toán sớm nhất ở giờ 267. Các giá trị trên đã tính từ SHA-256 bằng Node để dùng làm dữ liệu kiểm thử.

Điểm cơ bản `P` lấy đúng lực lượng, đúng khu. Nếu đồn/chốt đang hư **hoặc** khu thiếu ít nhất một dịch vụ thiết yếu, trừ 1 điểm tất cả, sàn 0 và không cộng dồn hai nguồn. Phế tích có 0 điểm và không thể kích hoạt kiện tiếp tế. Với lực lượng quân đội còn đủ điều kiện hoạt động, kho có kiện và sự cố đúng nhóm, thử trước kết quả ở `P+2`. Chỉ tiêu một kiện đã mua nếu số mục tiêu bị ảnh hưởng giảm. Mức cảnh báo trong UI được tính bằng cùng công thức lúc xem, còn kết quả chốt theo trạng thái đúng giờ sự cố.

```text
gap = max(0, T - protection)
hits = min(event.maxTargets, eligibleStoredTargets.length, ceil(gap / 2))
```

Áp dụng đúng một bước hư hại lên từng mục tiêu đầu danh sách trong số `hits`. Sự cố không lan sang khu khác. Công trình nguyên vẹn chuyển thành hư hại. Công trình đã hư có thể thành phế tích. Lọc phế tích và công trình đã phá khỏi danh sách tại thời điểm kết toán. Nếu hết đối tượng, kết quả bằng 0. Tiêu kiện và ghi hiệu ứng trong cùng một giao dịch với khóa duy nhất theo eventId. Kết quả xảy ra trong phiên học hiển thị dấu trạng thái tĩnh; báo cáo chi tiết xếp hàng tới sau phiên.

| Ví dụ đối chiếu cùng loại Bầy robot lạc, T=3 | Điểm đúng nhóm | Kết quả với 2 nhà hợp lệ |
|---|---:|---|
| Lắp Trạm cảnh sát trung tâm điểm dân sự 4, chưa có lực lượng quân đội | 0 | Hai nhà mỗi nhà hư một bậc |
| Chốt quân đội nguyên vẹn, thiếu kiện | 1 | Một nhà hư một bậc |
| Cùng chốt, còn một kiện và điện nước đầy đủ | 3 | Dùng 1 kiện, cả hai nhà nguyên vẹn |
| Doanh trại nguyên vẹn | 3 | Cả hai nhà nguyên vẹn, giữ kiện nếu có |
| Chốt đang hư, có một kiện | 0 → 2 | Một nhà hư một bậc, dùng kiện vì giảm được một nhà so với 2 ban đầu |

Điều cần xem trong bảng cân bằng là phí liên tục ở mỗi khu, không phải giá mua đồn một lần. Hai khu tiêu trung bình `2 × 7/3 = 4,67 đồng/tuần` cho điện nước khi duy trì đủ ngày. Dự trữ một kiện cho mỗi tuần đưa ngân sách thận trọng lên khoảng 5,67 đồng/tuần. 6 phiên 30 phút/tuần tạo 6 đồng và dư khoảng 0,33 đồng/tuần trong kịch bản đầy đủ ấy. Lịch 5 phiên 30 phút và một phiên 60 phút có thể duy trì bằng một lần đổi bạc xuống hai đồng, nhưng phải tính thêm nhịp tích bạc để mua đồn/chốt. 72 giờ dự trữ miễn phí thuộc về khu đầu và chỉ kích hoạt một lần, khu thứ hai cần ngân sách được báo trước. Rút cảnh báo dân sự và phòng thủ ngoài ở khu 2 là 50/50 theo bảng. Với một chốt có dự trữ, phí kiện trung bình khoảng 0,5 đồng/tuần nếu tương tác đều, tất cả đợt đều phải dùng kiện, và chưa tính thiệt hại. Với doanh trại đã hoạt động đủ dịch vụ, loại OUTER_PROBE sẽ được chặn bằng điểm cơ bản. Đây là một lựa chọn tiết kiệm chi định kỳ bằng đầu tư bạc, còn loại OUTER_WAVE ở giai đoạn sau cần thêm kiện.

Theo danh mục đề xuất, mở khu 2 tốn 3 đồng khảo sát và 1 đồng cho gói điện nước đầu, chưa gồm nhà ở. Từ lúc khu có nhà hoạt động, đợt đầu sớm nhất sau 72 giờ, trùng hạn dự trữ nếu đã khởi động gói cùng lúc. Bảng xác nhận phải hiện gói sẽ cạn và khu 2 có thể bị tấn công. Ngân sách chuẩn bị đủ hai nhóm là **6 đồng + 2 bạc, chưa tính nhà và vận hành khu 1** gồm 4 đồng mở khu, 1 đồng gói nạp kế và 1 đồng kiện, cùng 1 bạc đồn và 1 bạc chốt. Có thể mở trước với ngân sách tối thiểu, chấp nhận khả năng hư hại trong khi kiếm tiếp. Chuẩn bị đầy đủ chặn được cả hai sự cố cảnh báo cấp đầu, với điều kiện nạp điện nước đúng hạn. Với lịch 5 phiên 30 phút và một phiên 60 phút, quy đổi bạc cho ra 7 đồng/tuần nếu cần, đủ chi 5,67 đồng nhưng nhịp mua đồn/chốt cần giữ bạc trong những tuần gom vốn.

### Khoảng trống

Xác suất, độ khó và ngân sách là mô hình thử. Cần kiểm chứng thời gian cảnh báo có đủ để người học theo lịch vài phiên/tuần chuẩn bị, và xem lịch vắng vài ngày tác động thế nào lên khả năng phục hồi. Trường hợp ít người dùng cần so mức cảnh báo 24 giờ với 48 giờ trong thử nghiệm, giữ 24 giờ là giá trị mặc định của đặc tả này.

## Mất dịch vụ, hư hại và quay lại sau khi vắng

### Kết luận

Sự cố và thiếu bảo trì đều làm nhà cửa xuống cấp ngay trên dải pixel, còn số phút và quyền sở hữu mẫu đã mở lưu lâu dài. Người chơi có thể học kiếm xu ngay cả khi cả khu thành đống đổ nát.

### Phát hiện có nguồn

- Cities: Skylines II mô tả công trình xuống cấp và bỏ hoang khi thiếu bảo trì. Devlog Kingdom Two Crowns mô tả suy tàn hữu hình từ lúc người chơi ở nơi khác và cố ý bảo vệ một phần kết quả để tiếp tục được. [Paradox, Zones & Signature Buildings](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings) · [Kingdom Two Crowns, Conquest Update](https://store.steampowered.com/news/posts/?appids=701160&enddate=1634310001&feed=steam_community_announcements)

### Thiết kế đề xuất

Lưu tình trạng vật lý riêng khỏi trạng thái dịch vụ: `intact`, `damaged`, `ruined`. Khu mất điện/nước đổi ánh sáng và biển báo ngay. Tính từ lúc dịch vụ thiết yếu đầu tiên mất liên tục, 48 giờ đặt các công trình còn nguyên vẹn chịu ảnh hưởng xuống mức hư, 168 giờ đặt phần đã bỏ hoang thành phế tích. Mỗi mốc tạo hiệu ứng theo mức tối thiểu, vì vậy cập nhật lặp cùng giờ chỉ cho một kết quả. Sửa nguồn dịch vụ trong lúc mất điện được phép. Nạp gói điện nước làm sáng công trình còn hoạt động khi các nguồn đã phục hồi. Đặt lệnh sửa nhà khi khu có cả hai dịch vụ. Nếu toàn bộ khu thành đổ nát thì dừng phát sinh chi phí định kỳ mới. Để kích hoạt lại khu, sửa trạm nếu trạm hư, nạp 1 gói điện nước và sửa hoặc xây được tối thiểu một nhà có dân. Có thể chuẩn bị cho lần khôi phục này khi khu tạm ngừng và áp dụng khi điều kiện đủ. Mức tải và vị trí đã đặt có thể dành cho phế tích để khôi phục cùng chỗ, đồng bộ với lõi danh mục.

| Hạng mục | Hư nhẹ → nguyên vẹn | Phế tích → nguyên vẹn |
|---|---:|---:|
| Nhà mua bằng đồng | 1 đồng | 2 đồng |
| Nhà mua bằng bạc, trạm và điểm phòng vệ | 1 đồng | 1 bạc |
| Cao ốc/công trình mua vàng | 1 đồng | 1 bạc + 2 đồng |

Sửa đổi trạng thái cùng giao dịch trừ đúng số xu. Lệnh sửa chưa đủ tiền bị từ chối và giữ nguyên mọi số dư. Giữ quyền mẫu vàng, không thu vàng lại khi phục hồi. Giữ phút học tích lũy, đường, mốc đất đã mở, lịch sử tai nạn và quyền học phiên mới. Hư hại không trừ trực tiếp xu trong ví. Tách hiệu ứng trực quan khi chơi: đèn tắt là thiếu dịch vụ, mái nứt/giàn chống là nhà hư, nền gạch làm phế tích, một icon tĩnh ghi cảnh báo. Phía vòng lặp học chỉ cập nhật hình tĩnh gọn, màn quản trị hiện chi tiết lọc theo khu sau khi người dùng mở.

Sau khi vắng, áp dụng các mốc dịch vụ và cảnh báo đã lưu theo thứ tự thời gian thực UTC; nếu trùng thời điểm, cập nhật dịch vụ/độ nguyên vẹn trước rồi mới tính bảo vệ. Kết toán tối đa một sự cố tấn công đã cảnh báo, ghi một kết quả và không vẽ lại tấn công chưa từng được báo. Nếu đủ điều kiện phát cảnh báo mới ngay khi người dùng mở bảng, toàn bộ cửa sổ xem trước 24 giờ bắt đầu từ lần hiện mới. Khu vắng sạch dân chỉ có suy tàn/thông tin khôi phục và không nhận cảnh báo mới. Tái kích hoạt khu không cấp lại gói khởi đầu, không xóa số thứ tự sự cố.

Cần kiểm các trường hợp: ở đúng 24 giờ tới hạn thì sửa sau giờ tính không thay đổi kết quả; chạy hai lần cùng eventId chỉ trừ một kiện; buộc thoát lúc hiện cảnh báo, mở lại giờ đếm không đổi; đổi tiền cùng lúc mua đồn thất bại từng lệnh hợp lệ không âm ví; cháy/mất nguồn trước lúc cảnh báo kết toán làm tụt điểm; hiện cảnh báo khi có phiên đang chạy không đòi click; vắng bảy ngày chỉ trả một kết luận tấn công đã báo; tất cả nhà mọi cấp quay lại được bằng vật tư ghi rõ.

### Khoảng trống

Các chi phí phục hồi và ngưỡng 48/168 giờ cần so với ca học thực tế. Với các hạng mục giá 10 vàng, giữ quyền xây lại là đề xuất giữ thành quả hiếm. Có thể đo số phiên ngắn để khôi phục từ trắng tay và độ hữu hình của hư hại sau khi xem bản thử tại đúng kích thước taskbar.

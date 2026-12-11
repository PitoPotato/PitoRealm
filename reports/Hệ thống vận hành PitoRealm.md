# Hệ thống vận hành PitoRealm

**10 bạc mua Ga Trung Tâm, 10 vàng mua Tháp Bình Minh.** Người chỉ học phiên ngắn vẫn xây được một khu phố bằng đồng, bắt đầu với lều mái tôn hoặc chòi ván giá **1 đồng**. Giao diện là một dải thành phố pixel sát taskbar. Đường và đất mở theo thời gian học, dáng phố thay đổi theo công trình đã mua, còn đèn, nước và mái nhà cho thấy tình trạng từng khu. Khu mới tăng tiền vận hành và mở rủi ro. Cảnh sát xử lý sự cố trong phố, quân đội xử lý các cuộc tấn công từ bên ngoài. Đây là đặc tả V1 để lập trình và chơi thử. Giá, sức chứa và độ khó là thông số đề xuất cho PitoRealm.

## Phiên học cấp xu và mở đường

| Mốc chọn trước | Khi hoàn thành đủ | Tiến độ xây phố |
|---|---:|---:|
| 30 phút | 1 C (đồng) | +30 phút |
| 60 phút | 1 S (bạc) | +60 phút |
| 180 phút | 1 G (vàng) | +180 phút |
| Hủy hoặc gián đoạn trước khi hoàn thành | 0 | 0 |

Ví khởi đầu **0 C, 0 S, 0 G**. Nguồn phát hành xu là hoàn thành phiên đã chọn. Tiêu, đổi xu và thành phố hư hại đều giữ nguyên tổng phút đã ghi. Dân cư, công trình, sự kiện và thành tựu tạo cảnh hoặc ghi nhận. Giá cửa hàng thu đúng đơn vị niêm yết. Mỗi lệnh đổi do người dùng xác nhận với số lượng nguyên dương. **1 G đổi 3 S**, **1 S đổi 2 C**. Chiều quy đổi cố định từ vàng xuống bạc rồi đồng. Bảng mua hiện món còn thiếu và có thể dẫn đến màn xác nhận đổi riêng. Tháo dỡ không trả lại xu. [Tham chiếu phần thưởng phiên học của Pixeldoro](https://pixeldoro.io/) · [Tham chiếu danh mục tiền tệ chuyên biệt của Warframe](https://www.warframe.com/en/patch-notes/switch/28-2-0)

Mỗi lần chỉ có một phiên đang chạy. Alt+Tab, ẩn dải, đọc giấy và khóa màn hình khi Windows vẫn thức đều giữ phiên. Máy sleep hoặc hibernate dừng tích thời lượng và tiếp tục khi thức nếu tiến trình còn sống. Nút đóng bảng chỉ ẩn bảng. Thoát hẳn, tắt máy hay crash trước khi giao dịch hoàn tất chuyển phiên thành gián đoạn ở lần mở sau. Nếu giao dịch đã lưu, lịch sử và tiền đã có dù thông báo bị bỏ lỡ. Khi bấm hủy, đo thời lượng thật. Thiếu một giây thì hủy. Đã đủ thì hoàn thành. Phần thưởng tự ghi và có thể xem lại trong lịch sử. [Bộ đếm thời gian thức của Microsoft](https://learn.microsoft.com/windows/win32/api/realtimeapiset/nf-realtimeapiset-queryunbiasedinterrupttime)

| Khu | Tổng phút để hiện nút mở | Phí mở | Gói điện nước đầu |
|---|---:|---:|---:|
| K1 | 0 | 0 | Tặng 72h một lần khi dựng nhà có dân đầu tiên |
| K2 | 360 | 3 C | +1 C cùng giao dịch mở khu |
| K3 | 900 | 6 C + 1 S | +1 C cùng giao dịch mở khu |
| K4 | 1.800 | 10 C + 2 S | +1 C cùng giao dịch mở khu |

Cần mở các khu theo thứ tự. Mỗi khu có số ô xây bằng **min(8, 2 + floor((phút đủ − mốc khu)/30))**, tính từ khi đủ mốc. Đường và ô đã đủ mốc ở khu chưa mua hiện mờ. Cảnh cho thấy cả phút tích lũy lẫn thành phố đang vận hành. Mỗi khu có thêm ba vị trí riêng cho nâng điện nước, đồn cảnh sát và chốt quân đội. Cảnh sát và quân đội khả dụng từ K2. Đặt nhà cần đúng số ô liền nhau và đủ tải. Mỗi khu chịu **4 tải**, nâng lên 6 rồi 8. Tính tải xây dựng từ tất cả công trình còn đặt, gồm cả nền phế tích dành để xây lại. Giới hạn một bản cũng tính các nền phế tích. Khi trạm nâng cấp hư, công suất vận hành về 4. Tạm ngắt các công trình tải dương từ mới nhất đến cũ nhất đến khi vừa tải, hòa theo ID lớn trước. Khi sửa trạm, dùng lại công suất đã mua. [Thiết kế phân khu và công trình biểu tượng của Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings)

## Bảng giá từ chòi ván đến Tháp Bình Minh

Các mốc tính theo phút học tích lũy. Ô là số vị trí liền nhau theo chiều ngang. Hộ là sức chứa, phục vụ hoạt ảnh sinh hoạt. Công trình nâng cấp thay mục cũ tại chỗ. Giới hạn mặc định là đất và tải, còn giới hạn riêng ghi trong bảng. Có thể dỡ công trình để giải phóng ô và tải, hoặc dời trong cùng khu với **1 C**, giữ nguyên cấp hư và ID. Mỗi giao dịch mua vàng cấp một quyền mẫu riêng có ID duy nhất. Công trình đang đặt hoặc thành phế tích giữ quyền đó. Dỡ công trình giải phóng quyền để dùng lại. Sau khi dỡ, dựng lại bằng mức phí phục hồi trong bảng bên dưới, phải đạt điều kiện đặt và giữ nguyên ID quyền. Mỗi quyền gắn với tối đa một công trình đang đặt, kể cả nền hư. Giới hạn theo khu hoặc thành phố áp dụng thêm.

| ID | Mục | Giá | Ô / tải / hộ | Mốc | Giới hạn hoặc công dụng |
|---|---|---:|---:|---:|---|
| home_tin_shack | Lều mái tôn | 1 C | 1 / 1 / 1 | 30 | Một cửa sổ, mái thấp |
| home_plank_hut | Chòi ván | 1 C | 1 / 1 / 1 | 30 | Vách chắp vá |
| home_extended_wood | Nhà gỗ cơi nới | 2 C | 1 / 1 / 2 | 60 | Có hiên và hai cửa |
| home_alley_clump | Cụm nhà hẻm | 3 C | 2 / 2 / 4 | 90 | Hai mái thấp |
| street_tree | Cây và ghế | 1 C | 1 / 0 / 0 | 30 | Trang trí |
| street_lamps | Đèn đường | 2 C | 1 / 0 / 0 | 60 | Sáng khi có điện |
| market_rooftops | Chợ Mái Tôn | 10 C | 2 / 1 / 0 | 300 | 1/khu, đặt ở khu đã có dân |
| home_brick | Nhà gạch cũ | 1 S | 1 / 2 / 3 | 60 | Nhà hai đến ba tầng |
| home_old_midrise | Chung cư cũ | 2 S | 2 / 2 / 5 | 120 | Bốn tầng |
| home_rowhouses | Dãy nhà phố | 3 S | 2 / 2 / 6 | 180 | Có sân chung |
| utility_substation | Trạm nâng công suất | 3 S | 0 / 0 / 0 | 180 | 1 vị trí riêng/khu, tải 4 → 6 |
| utility_grid_upgrade | Nâng lưới điện nước | +5 S | 0 / 0 / 0 | 360 | Cần trạm 6, tải 6 → 8, tổng 8 S |
| civic_central_station | Ga Trung Tâm | 10 S | 3 / 2 / 0 | 600 | 1 thành phố, thêm tàu đi qua |
| tower_residential | Cao ốc dân cư | 1 G | 2 / 3 / 10 | 180 | Khối kính cao đầu tiên |
| tower_garden | Cao ốc vườn tầng | 2 G | 2 / 3 / 11 | 360 | 1/khu |
| tower_clock | Tháp Đồng Hồ | 3 G | 2 / 3 / 12 | 540 | 1 thành phố |
| tower_twin | Tháp Đôi | 5 G | 3 / 4 / 16 | 900 | 1 thành phố |
| tower_crown | Tháp Vương Miện | 7 G | 3 / 4 / 18 | 1.260 | 1 thành phố |
| landmark_dawn | Tháp Bình Minh | 10 G | 4 / 4 / 0 | 1.800 | 1 thành phố, thắp đèn nóc khi hoàn tất phiên và có điện |

Giỏ **10 C** mua Chợ Mái Tôn hoặc một lều, một nhà gỗ, một cụm nhà hẻm, ba gói điện nước mua dần và một kiện phòng vệ. Giỏ **10 S** mua Ga Trung Tâm hoặc chung cư 2 S, nhà gạch 1 S, đồn cảnh sát 1 S, chốt quân đội 1 S, nâng doanh trại 2 S và trạm nâng công suất 3 S. Giỏ thứ hai cần K2 đã mở. Ga dùng hai tải nên có thể đặt cạnh lều ở tải cơ bản. Giỏ **10 G** mua Tháp Bình Minh hoặc Tháp Đôi 5 G, Đồng Hồ 3 G và cao ốc vườn 2 G. Ba món này đặt qua ba khu, trong đó khu chứa Tháp Đôi có nhà tải 1 và công suất ít nhất 6. Tháp Bình Minh cần bốn ô liền và bốn tải trống. Một vị trí hợp lệ là khu đang có một lều, đã nâng công suất lên 6 bằng 3 S, dùng tổng năm ô và năm tải. **10 G là giá tháp**, thời gian tối thiểu để kiếm là **mười phiên 180 phút, tức 30 giờ học** trước những khoản khác. [Nhà thấp và nhà cao trong cùng thành phố của Anno 1800](https://news.ubisoft.com/en-us/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started)

## Vận hành, cảnh báo và khả năng hồi phục

**1 C mua thêm 72 giờ điện nước cho một khu.** Dự trữ tối đa 144 giờ, do đó chỉ nối thêm một gói khi còn tối đa 72 giờ. Đặt gói đầu K2–K4 ở trạng thái chờ và khởi động đếm sau khi có nhà đầu tiên. Mỗi khu có hai trạm nguồn cố định, khởi tạo nguyên vẹn lúc mở khu và tách khỏi trạm nâng công suất. Dùng ID dạng K2/basic_power và K2/basic_water, tải 0, ô 0. Trạm nguồn hư hoặc đổ ngừng dịch vụ tương ứng và áp giá sửa hạ tầng. Trạm nâng hư chỉ làm giảm công suất. Khu đã có dân coi là hoạt động cho tới khi mất hết nhà ở, kể cả trong thời gian thiếu dịch vụ. Mốc dự trữ tính theo UTC cả khi app đóng. Khi một trạm nguồn hư, hạn gói vẫn trôi. Gói hết thì cả hai dịch vụ ngừng. Cảnh báo điện nước hiện khi còn 24 giờ. Tùy chọn tự nạp mặc định tắt. Khi bật, chỉ ngay sau giao dịch trả thưởng phiên học, app có thể dùng tối đa 1 C tổng cộng cho khu đang hoạt động, hai nguồn tốt, còn tối đa 24 giờ. Chọn hạn gần nhất rồi ID khu nhỏ nhất. Tự nạp lấy trong số đồng đang có sau trả thưởng, áp dụng riêng lúc ghi nhận phiên thành công.

| ID | Dịch vụ tại đúng khu | Giá | Điểm hoặc sức chứa |
|---|---|---:|---|
| police_post | Đồn cảnh sát | 1 S | 2 điểm dân sự |
| police_hq | Nâng trụ sở cảnh sát | +3 S | 4 điểm dân sự, thay đồn |
| guard_outpost | Chốt quân đội | 1 S | 1 điểm phòng thủ ngoài |
| guard_barracks | Nâng doanh trại | +2 S | 3 điểm phòng thủ ngoài, thay chốt |
| defense_supply | Kiện tiếp tế | 1 C | +2 điểm trong một sự cố phù hợp, tối đa 3 kiện/khu |

Mỗi đồn hoặc chốt đã gồm lực lượng cơ bản. Hai vị trí hỗ trợ dùng 0 tải và 0 ô nhà, phí vận hành nằm trong gói khu. Xe tuần tra và lính là hoạt ảnh của trạng thái. Cảnh sát, tức lực lượng công an trong game, xử lý việc trong khu. Quân đội dùng điểm riêng để bảo vệ trước robot từ ngoài. Phạm vi tính điểm là khu đặt đồn hoặc chốt. [Chức năng cảnh sát trong Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/city-services-districts-policies) · [Lực lượng và suy tàn trong Kingdom Two Crowns](https://store.steampowered.com/news/posts/?appids=701160&enddate=1634310001&feed=steam_community_announcements)

| Mã | Sự cố | Điểm đe dọa | Trọng số | Điều kiện | Mục tiêu tối đa |
|---|---|---:|---:|---|---|
| LOCAL_VANDAL | Phá phách khu phố | 2 | 35 | K2 đã hoạt động | 1 nhà |
| OUTER_PROBE | Bầy robot lạc | 3 | 35 | K2 đã hoạt động | 2 nhà |
| LOCAL_BREAK | Quấy phá khu dân cư | 4 | 15 | Có ít nhất 3 khu hoạt động | 1 nhà |
| OUTER_WAVE | Đoàn robot hoang | 5 | 15 | Có ít nhất 3 khu hoạt động | 2 nhà hoặc trạm điện/nước |

Chọn khu hoạt động từ K2 trở đi, có nhà chưa thành phế tích và có mục tiêu hợp lệ. K1 chỉ chịu suy tàn do vận hành. Có tối đa **một cảnh báo đang chờ**. Mốc có thể báo đầu tiên là lúc K2 hoạt động lần đầu +48 giờ, cộng thêm 0–48 giờ ngẫu nhiên theo số nguyên. Sau đợt trước, mốc kế là giờ kết toán theo lịch +120 giờ, cộng thêm 0–48 giờ ngẫu nhiên. App công bố sau mốc đó tại lần tương tác hợp lệ, gồm mở bảng, bắt đầu hoặc hoàn thành phiên. Mỗi cảnh báo cho đủ **24h**, hiện khu, loại, mức đe dọa và kết quả ước tính theo trang bị hiện tại. Cảnh báo đã công bố vẫn tới hạn theo lịch khi app đóng. Mở lại xử lý đợt đã công bố nếu đến hạn. Cảnh báo chưa công bố có trọn 24 giờ tính từ lúc app thật sự hiện. [Cách Against the Storm hiển thị điều kiện kích hoạt hiểm họa](https://eremitegames.com/stormbird-update/)

Lần rút dùng bốn byte đầu SHA-256 của chuỗi UTF-8 **citySeed|eventSeq|label**, đọc thành số nguyên 32 bit không dấu big endian. Lấy dư theo 49 với nhãn delay, theo tổng trọng số còn đủ điều kiện với kind, theo số khu ứng viên đã xếp ID với district. Duyệt loại theo thứ tự bảng. Chọn mục tiêu không lặp theo ID bằng target:0, target:1 trên danh sách còn lại. Lưu cảnh báo, mục tiêu theo thứ tự và sequence cùng giao dịch. Tới hạn chỉ xử lý mục tiêu đã lưu còn hợp lệ. Nếu khu đã ngủ hoặc hết mục tiêu, ghi bỏ qua và giữ vật tư. Seed thử **pito-demo** ở 2 khu cho jitter 22 giờ, sự cố đầu là LOCAL_VANDAL. Nếu tương tác đúng lúc đủ điều kiện, báo ở giờ 70 và kết toán ở giờ 94 kể từ lúc K2 hoạt động.

Tại giờ kết toán, lấy đúng điểm của cảnh sát hoặc quân đội tại khu đó. Đồn hoặc chốt bị hư hay khu đang thiếu dịch vụ đều giảm một điểm, sàn 0, áp một lần. Mức giảm vẫn áp dụng nếu dịch vụ chỉ mất sau khi cảnh báo đã công bố. Phế tích cho 0 điểm. Với quân đội có chốt dùng được và có kiện, so kết quả trước và sau khi cộng 2 điểm. Tiêu tối đa một kiện nếu giảm số mục tiêu hư. Công thức là **số hư = min(giới hạn mục tiêu của loại, số mục tiêu hợp lệ đã lưu, ceil(max(0, đe dọa − phòng vệ)/2))**. Mỗi mục tiêu tính một bậc. Nguyên vẹn thành hư, hư thành phế tích. Ví dụ Bầy robot lạc đe dọa 3 và có hai nhà hợp lệ. Có trụ sở cảnh sát nhưng thiếu chốt thì cả hai nhà hư. Có chốt 1 điểm thì một nhà hư. Chốt và một kiện cho 3 điểm, chặn hết. Doanh trại 3 điểm tự chặn và giữ kiện. Khi đang học, dải chỉ đổi trạng thái tĩnh, báo cáo hiện khi người dùng mở bảng.

| Tình trạng | Điều kiện và hiệu ứng |
|---|---|
| Mất dịch vụ | Đèn tắt hoặc hiện biểu tượng nước, bắt đầu một chu kỳ thiếu dịch vụ |
| Thiếu liên tục 48h | Nhà ở và công trình dân sự, thương mại trên ô xây còn nguyên chuyển hư, mái nứt hiện trên dải |
| Thiếu liên tục 168h | Nhà ở và công trình dân sự, thương mại trên ô xây chuyển phế tích. Khu mất hết nhà ở chuyển ngủ, dừng hao phí. Phát cảnh báo mới cho khu sau khi tái kích hoạt |
| Phục hồi | Sửa nguồn điện/nước ngay khi đang mất dịch vụ, nạp một gói nếu cần, sửa hoặc dựng một nhà có dân sau khi dịch vụ trở lại |

Hai ngưỡng dùng cùng mốc mất dịch vụ và mỗi ngưỡng ghi một lần. Khâu suy tàn theo thời gian bảo toàn vật lý của hai trạm nguồn, trạm nâng, điểm phòng vệ và đồ trang trí. Sự cố OUTER_WAVE vẫn có thể làm hỏng hai trạm nguồn. Khi cả điện lẫn nước trở lại, kết thúc chu kỳ. Nếu sự cố hoặc tháo dỡ làm khu mất hết nhà ở thì chuyển ngủ ngay. Trong khu ngủ, gói phục hồi chạy tối đa 72h để người chơi dựng lại nhà đầu, sau đó khu hoạt động nếu có dân hoặc quay về ngủ khi đã cạn. Gói miễn phí K1 vẫn tính một lần. Đường, phút học và quyền mẫu vàng được lưu, kể cả khi cả phố đổ. Màn bắt đầu phiên luôn mở được. [Suy tàn và bỏ hoang công trình trong Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings)

| Loại công trình | Hư → nguyên vẹn | Phế tích → nguyên vẹn |
|---|---:|---:|
| Công trình trả đồng | 1 C | 2 C |
| Công trình trả bạc, hạ tầng và điểm phòng vệ | 1 C | 1 S |
| Công trình trả vàng đã có quyền mẫu | 1 C | 1 S + 2 C |

## Kiểm tra ngân sách trước khi mở thêm khu

Mô hình tính 28 ngày với một khu và một nhà, gói miễn phí đủ ngày 1–3, chín gói trả phí ở ngày 4, 7, 10, 13, 16, 19, 22, 25, 28. Thu nhập cùng ngày đến trước hạn. Các khoản trong bảng gồm nhà đầu, tiền vận hành, và đổi bạc xuống đồng khi thiếu. Hàng một khu loại trừ xây thêm, sự cố và sửa chữa.

| Lịch lặp mỗi tuần | Mua nhà đầu | Dư ngày 7 | Dư ngày 14 | Dư ngày 28 |
|---|---|---:|---:|---:|
| Ngày 1, 3, 5 học 30p | Lều 1 C | 0 C | 1 C | 2 C |
| Các ngày 1–5 học 30p | Lều 1 C | 2 C | 5 C | 10 C |
| Ngày 1, 3, 5 học 60p | Nhà gạch 1 S | 1 S | 3 S | 6 S + 1 C |
| Ngày 1, 3, 5 học 30p và ngày 2 học 60p | Lều 1 C | 1 S | 2 S + 1 C | 4 S + 2 C |
| Ngày 1, 2, 4, 6 học 30p và ngày 1 học 180p | Lều 1 C | 1 G + 1 C | 2 G + 3 C | 4 G + 6 C |

Một khu dùng trung bình **2,33 C/tuần**. K2 cần **4 C** để mở và có gói đầu. Chuẩn bị đủ hai nhóm phòng vệ tốn **6 C + 2 S**, gồm mở khu, nạp kế, một kiện và hai chốt, chưa gồm nhà K2 và chi phí K1. Đợt đầu sớm nhất sau 72h kể từ lúc K2 hoạt động. Khi nuôi hai khu, tiền điện nước trung bình **4,67 C/tuần**. Dự phòng một kiện/tuần đưa ngân sách lên **5,67 C/tuần**, trước sửa chữa. Năm phiên ngắn kiếm 5 C nên cần gom quỹ, tăng nhịp học hoặc đổi bạc khi mở thêm. Doanh trại giảm khoản kiện ở tấn công nhẹ. Người muốn tích vàng có thể duy trì một khu và để phần còn lại chờ mở. [Tiền lệ hiển thị chi phí mở rộng trong Cities: Skylines II](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/tile-upkeep-explained)

## Cấu trúc bản Windows và tiêu chí chạy được

Phương án triển khai là **WPF/C# và SQLite cục bộ**. Dải ngang mặc định 960 × 80 DIP, giới hạn 75% bề rộng vùng làm việc, neo cách đáy vùng làm việc của màn hình 4 DIP. Dùng pixel scaling gần nhất. Nhà thấp khoảng 16 DIP, nhà bạc khoảng 26 DIP, cao ốc 54–70 DIP để đọc được khi liếc. Cửa sổ cảnh cho chuột xuyên và giữ focus ở ứng dụng người dùng đang mở. Một nút và menu khay mở bảng điều khiển dùng được bằng Tab và bàn phím. Timer chạy khi dải ẩn. Đường, mái, ánh sáng, biểu tượng dịch vụ và hiệu ứng phế tích phản ánh trạng thái đã lưu. [Tính năng cửa sổ layered của Windows](https://learn.microsoft.com/windows/win32/winmsg/window-features#layered-windows)

| Bảng | Trường và khóa tối thiểu |
|---|---|
| profile, wallet | profile_id, rules_version, completed_focus_ms, simulated_until_utc, starter_grant_used, seed, event_seq, next_notice_at, auto_topup. Ba số dư nguyên ≥ 0 |
| focus_session, operation | preset, elapsed_awake_ms, state, giờ UTC lịch sử, runner_id. Một running mỗi hồ sơ. operation_id duy nhất, source_ref, ba số delta, effective_at và kết quả |
| district, building, occupancy | Khu, trạng thái, hạn gói, giới hạn tải, nguồn lỗi, outage_cycle_id và mốc, kho. Công trình, loại và giá gốc, cấp hư, giờ xây. Duy nhất theo khu, loại vị trí và chỉ số ô |
| blueprint_unlock, city_event | Quyền mẫu có ID duy nhất theo giao dịch mua. building.entitlement_id duy nhất trong tập công trình đang đặt. Sự cố giữ ID, sequence, rules_version, đe dọa, khu, danh sách mục tiêu đã lưu, giờ cảnh báo, giờ tới, trạng thái và kết quả. Chỉ một cảnh báo đang chờ |

Mỗi thao tác qua một bộ ghi tuần tự và một giao dịch. Thưởng phiên có khóa focus:id, tự nạp có khóa autopack:session_id, kết toán sự cố có khóa event:id:resolve, ngưỡng suy tàn ghi theo outage_cycle_id và ngưỡng. Cùng khóa trả lại kết quả cũ. Kiểm ví, kho, vị trí và công suất trước khi commit tiền cùng thay đổi tài sản. Khi mở app, xử lý các mốc quá hạn theo thời gian tới max(giờ đã mô phỏng, UTC hiện tại). Tại cùng thời điểm, ghi thưởng và tự nạp nếu hợp lệ, cập nhật tiện ích và suy tàn, kết toán cảnh báo, cập nhật lại tiện ích, rồi xử lý lệnh tay. Hạn, giờ đã mô phỏng và nhật ký lưu cùng thay đổi. UI đọc snapshot sau commit. Dùng phiên bản danh mục để giá thay đổi vẫn giữ quyền sở hữu cũ. [SQLite về giao dịch](https://www.sqlite.org/lang_transaction.html) · [SQLite về chỉ mục UNIQUE có điều kiện](https://sqlite.org/partialindex.html)

| Thứ tự triển khai | Điều kiện nghiệm thu |
|---|---|
| 1. Timer, ví, dải | Hủy 29:59 được 0, hủy ở 30:00 được 1 C. Sleep giữa phiên giữ tiến độ đã học. Crash sau commit mở lại có đúng một xu. Cảnh click xuyên trên hai màn hình và các mức DPI |
| 2. Danh mục, đất, tiện ích | Xu đầu mua lều. Hai lệnh mua cùng ô chỉ một thành công. Đổi 1 G rồi 1 S cho 2 S + 2 C. Nạp vượt 144h giữ nguyên ví. Nhà 10 G hợp lệ trong khu nâng công suất |
| 3. Khu mới, phòng vệ | Tái tạo seed pito-demo. Tắt app khi đã có cảnh báo rồi mở lại cho một kết quả. Đội sai nhóm không đổi mức bảo vệ. Kiện chỉ tiêu khi giảm hư. Thiếu điện làm suy yếu lực lượng |
| 4. Phục hồi, chơi thử | Các mốc 48h và 168h chỉ chạy một lần. Từ ví trống và nhà đổ vẫn có thể học, sửa trạm, nạp nước và dựng nhà. Kiểm 28 ngày bằng đồng hồ giả rồi thử với lịch học thật |

Nên đo số phiên cần để có nhà đầu, chi cho vận hành trên tổng xu kiếm được và tỷ lệ người chơi chuẩn bị được trước khi cảnh báo hết hạn. Nếu người mới chạm được căn nhà đầu mà thường xuyên kẹt tiền trước khi mở khu 2, ngân sách mở rộng hay nhịp cảnh báo là hai tham số cần thử lại. Mô hình 28 ngày và các phép tính sự cố là kiểm tra số học. Độ khó, cảm giác thích thú và trải nghiệm Windows thực tế cần playtest.

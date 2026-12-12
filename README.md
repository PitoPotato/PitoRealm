# PitoRealm

<img src="docs/images/logo.png" width="112" alt="Logo PitoRealm, ngọn lửa pixel màu vàng trên nền xanh đậm">

PitoRealm là ứng dụng học tập và xây thành phố pixel cho Windows. Dùng timer để ghi lại thời gian học và kiếm xu. Dùng xu để mở đất, dựng công trình và phát triển thành phố trên dải phố sát taskbar.

## Cài đặt

1. Tải `PitoRealm-v1.5.0-win-x64.zip` từ [GitHub Releases](https://github.com/PitoPotato/PitoRealm/releases/latest).
2. Giải nén toàn bộ ZIP vào một thư mục cố định rồi mở `PitoRealm.Desktop.exe`. Bản Windows x64 đã kèm .NET Runtime.
3. Bấm **MINI** trên dải phố để mở đồng hồ thu gọn. Menu chuột phải của biểu tượng PitoRealm trong khay hệ thống cũng có **Mini study timer** và **Open study dashboard**.

Để mở Mini Timer ngay khi khởi động ứng dụng, chạy `PitoRealm.Desktop.exe --mini-timer`. Để ứng dụng chạy khi đăng nhập Windows, tạo shortcut trỏ tới EXE trong thư mục `shell:startup` và thêm `--background` vào cuối trường **Target**.

Cơ sở dữ liệu mặc định nằm ở `%LOCALAPPDATA%\PitoRealm\city.db`. Khi cập nhật, thoát PitoRealm từ khay hệ thống và sao lưu tệp lưu trước khi chạy bản mới. PitoRealm 1.3.0 chuyển dự trữ theo giờ của thành phố sang hệ thống nhiên liệu và điện theo đơn vị. Khi quay về bản cũ, dùng bản sao lưu được tạo trước khi mở save bằng bản mới. Có thể chuyển sang thành phố demo trong menu **Switch city** để thử tính năng trên tệp lưu riêng.

## Nhịp phố

Trên dải phố, cư dân có thể dừng lại chào nhau, trò chuyện bằng biểu tượng trong bóng thoại trắng, chia táo hoặc đi dạo cùng nhau. Khi đi một mình, họ có thể mải nghĩ hoặc ngân nga. Các tương tác tạm dừng khi thành phố có biến cố.

Mỗi kỷ nguyên có chuyển động riêng trên các công trình nguyên vẹn đang hoạt động, từ khói bếp, cờ bay và guồng nước đến thang máy và tàu bay. Dải phố tôn trọng tùy chọn hiệu ứng động của Windows. Các hoạt cảnh này chỉ dùng để hiển thị, không tiêu hao tài nguyên trong game.

## Ảnh giao diện

Ảnh chụp từ cửa sổ ứng dụng trên Windows với dữ liệu minh họa.

| Bảng học tập | Mini Timer với huy chương streak |
| --- | --- |
| <img src="docs/images/study-dashboard.png" width="650" alt="Bảng học tập PitoRealm với mục tiêu và thống kê streak"> | <img src="docs/images/mini-timer.png" width="232" alt="Mini Timer với ngọn lửa pixel và huy chương 14 ngày"> |

![Bảng thành phố PitoRealm với các công trình đã mở khóa](docs/images/city-panel.png)

## Chạy phần lõi

Lõi mô phỏng dùng SQLite và có cầu nối JSON. `WorldRules.cs` chứa kỷ nguyên, công trình, phí và biến cố hiện hành. `Rules.cs` và [đặc tả hệ thống cũ](<reports/Hệ thống vận hành PitoRealm.md>) mô tả chế độ bốn khu để hỗ trợ save và ứng dụng đời trước.

Yêu cầu .NET 10 SDK. Với SDK trên PATH, chạy các lệnh sau từ thư mục gốc.

```powershell
dotnet build PitoRealm.slnx
dotnet run --project tests/PitoRealm.Scenarios
dotnet run --project src/PitoRealm.Host -- catalog
dotnet run --project src/PitoRealm.Host -- snapshot
```

Trên máy đã cài SDK cục bộ để phát triển PitoRealm, có thể thay `dotnet` bằng `& (Join-Path $env:LOCALAPPDATA 'PitoRealm/dotnet/dotnet.exe')`. `--db <đường-dẫn>` chọn tệp lưu riêng. Mặc định là `%LOCALAPPDATA%\PitoRealm\city.db`. `--seed pito-demo` đặt seed khi tạo thành phố mới. Mỗi tệp lưu có một tiến trình sở hữu tại một thời điểm. Đóng tiến trình cũ trước khi mở cùng tệp từ công cụ khác.

## Ứng dụng Desktop

`src/PitoRealm.Desktop` là ứng dụng WPF cho Windows 10 và 11. Giao diện mặc định dùng tiếng Anh. Bấm **City**, **Study** hoặc một ô đất trên dải để mở cửa sổ PitoRealm. Thanh bên cho phép chuyển giữa **City** và **Study**. Dùng **Esc** hoặc nút **×** để ẩn cửa sổ. Nút **SET** trên dải và mục **Settings** trong khay hệ thống mở cài đặt hiển thị và bộ đếm học. Lựa chọn hiển thị được lưu trong `desktop.json` cạnh tệp lưu.

```powershell
dotnet run --project src/PitoRealm.Desktop
dotnet run --project src/PitoRealm.Desktop -- --demo
dotnet run --project src/PitoRealm.Desktop -- --demo-large
dotnet run --project src/PitoRealm.Desktop -- --test
dotnet run --project src/PitoRealm.Desktop -- --db 'C:\path\thu.db' --seed pito-demo --background
dotnet run --project src/PitoRealm.Desktop -- --preview 'C:\path\preview.png'
```

| Tham số | Tác dụng |
|---|---|
| `--db <đường-dẫn>` | Tệp lưu. Mặc định giống lõi |
| `--demo` | Mở làng Nguyên thủy đã đủ công trình để thử lên Đồ đá. Lưu ở `%LOCALAPPDATA%\PitoRealm\demo-eras\city.db` |
| `--demo-large` | Mở thành phố Hiện đại với công trình của các kỷ nguyên trước và đủ điều kiện để thử lên Tương lai. Lưu ở `%LOCALAPPDATA%\PitoRealm\demo-large-eras\city.db` |
| `--test` | Mở thành phố Kiểm thử với các nút gọi biến cố và tua diễn tập. Lưu ở `%LOCALAPPDATA%\PitoRealm\test-eras\city.db` |
| `--seed <giá-trị>` | Seed khi tạo thành phố mới |
| `--background` | Khởi động với dải phố và icon khay. Chọn trực tiếp một ô đất hoặc bấm **City** để mở bảng |
| `--mini-timer` | Mở Mini Timer khi khởi động |
| `--preview <ảnh.png>` | Xuất ảnh mọi công trình ở các trạng thái, phông nền từng kỷ nguyên và các dải phố mẫu trên nền sáng và tối, rồi thoát. Không đụng tệp lưu |

Dùng **Switch city** trong menu chuột phải của icon khay hệ thống để chuyển giữa các thành phố. Mỗi thành phố ghi tiến độ vào tệp lưu riêng.

Trong mục **Biến cố** của demo, chọn mức đột kích hoặc bạo động rồi bấm **Chạy diễn tập**. Diễn tập chạy trên bản sao trong bộ nhớ với 6 giây cảnh báo. Dùng **Kết thúc diễn tập** để trở về thành phố đang lưu.

Ở bản **Kiểm thử**, mở **Incidents** để gọi cướp có vũ trang, vây thành, xe hơi nước mất kiểm soát, drone, đĩa bay hoặc bạo động do mất điện. Có thể bỏ qua cảnh báo, tua đến kết quả hoặc kết thúc để hoàn tác. Các nút tua chỉ áp dụng cho bản sao diễn tập.

Khi chạy exe đã build bằng SDK cục bộ thay vì qua `dotnet run`, đặt `$env:DOTNET_ROOT = Join-Path $env:LOCALAPPDATA 'PitoRealm/dotnet'` trước. Nếu thiếu biến này, exe báo lỗi không tìm thấy runtime.

Hiển thị dải phố

- Dải phố nằm sát taskbar và phủ từ mép trái đến mép phải của màn hình đã chọn. Công trình nằm trên một tuyến đất chung. Các ô được mua theo thứ tự từ trái sang phải.
- Dải phố thuộc lớp desktop của Explorer, ngay trên wallpaper và dưới icon, widget desktop và các cửa sổ ứng dụng. Dải phố hiện ở phần desktop được lộ.
- Bấm trực tiếp ô đất trên dải sát taskbar để mở ô đó trong phần **City**. Ô trống mở danh mục mẫu. Chọn một mẫu để xem công trình, giá và toàn bộ phần đất dự kiến ngay trên dải. Chọn ô có nhà để xem hư hại, sửa, dời hoặc nâng cấp. Có thể dùng dãy nút ô đất trong cửa sổ bằng chuột hoặc bàn phím. Nâng cấp dùng mẫu cùng loại thuộc kỷ nguyên mới hơn đã mở, tính giá của mẫu mới và giữ mức hư hại hiện tại.
- Mở **Residents** để chọn loại cư dân và tuyển riêng bằng xu đồng. Mỗi kỷ nguyên mở hai loại với giá 1 hoặc 2 đồng. Cư dân đã tuyển giữ trang phục của kỷ nguyên họ xuất thân. Mỗi công trình còn đứng tăng ít nhất một chỗ, nhà ở tăng theo loại nhà. Chỉ số **POP** trên dải theo dạng dân hiện có/sức chứa. Nếu sức chứa giảm sau khi dỡ nhà hoặc công trình sập, thành phố giữ dân hiện tại và chỉ tuyển thêm khi có chỗ trống.
- Góc phải của dải hiện số xu đồng, bạc và vàng. Bấm số xu để mở **Wallet**, **City** để mở hoặc thu bảng thành phố và **Study** để mở bảng Học tập.
- Cửa sổ PitoRealm có thể di chuyển và thay đổi kích thước. Chọn **City** hoặc **Study** ở thanh bên để chuyển phần đang xem.
- Trong **Settings**, chọn **Display 1**, **Display 2** hoặc màn hình khác có kết nối. Khi màn hình đã chọn bị ngắt kết nối, thành phố hiện trên màn hình chính.
- Bấm **Start study** để mở tab **Timer** trong bảng Học tập. Chọn **Subject** và **Task / goal** để gắn phiên vào môn và mục tiêu. Có thể chọn riêng môn hoặc học tự do. Bấm **Study** trên một đầu việc sẽ chọn sẵn cả hai. Timer có mốc 30/60/180 phút, thời lượng tùy chỉnh từ 1 đến 720 phút, chế độ bấm giờ tự do và **Focus guard**.
- Mở đồng hồ nhỏ bằng nút **MINI** trên dải phố, nút **Mini** trong Study hoặc mục **Mini study timer** ở khay hệ thống. Mini hiển thị một đồng hồ chính. Thông báo nghỉ tự động xuất hiện trong 5 phút cuối và cập nhật theo phút. Nút **⋯** mở tùy chọn của đồng hồ, còn nút **↗** mở tab **Timer** trong Study. Kéo ngọn lửa hoặc mặt đồng hồ để di chuyển.
- Trong **Settings → Study timer**, mặc định cứ 45 phút học thì nghỉ 15 phút. Với **Automatic breaks**, nút **Skip break** bỏ lượt nghỉ hiện tại và học tiếp. Với **Accumulate break time**, dùng **Take break** khi có phút nghỉ và **Resume study** để giữ lại phần chưa dùng. Bật **Wait for me to resume when a break ends** để đồng hồ chờ bạn bấm học tiếp sau khi hết giờ nghỉ. Phút nghỉ đã tích lũy được giữ qua các phiên và lần mở app. Thời gian nghỉ dừng bộ đếm học và không được tính thưởng.
- Dùng **Save & end** ở Mini hoặc Study để lưu số phút đã học và nhận xu theo mốc thực tế, kể cả khi chưa đạt mục tiêu đếm ngược. **Discard session** bỏ phiên. Tóm tắt trong **Timer** và **History** ghi giờ học, giờ nghỉ đã dùng, số dư nghỉ lúc kết thúc và xu của timer.
- Trong **Plan**, tạo môn và đầu việc. Thêm số phút mục tiêu cùng hạn chót để thấy số phút cần học hôm nay và dự kiến mỗi ngày từ ngày mai. Thời lượng học vượt kế hoạch hôm nay giảm số phút cần chia cho những ngày còn lại.
- Trong **Progress**, chọn **Today**, **Last 7 days** hoặc **This week** để xem tổng thời lượng và tỷ lệ theo môn. Bấm vào một môn hoặc cột ngày để mở các phiên tương ứng trong **History**. **Study calendar** hiển thị thời gian học từng ngày trong 12 tháng gần nhất. Rê chuột lên ô để xem thời lượng hoặc bấm để mở lịch sử của ngày đó. Mục tiêu tuần tính từ thứ Hai đến Chủ nhật và mặc định là 150 phút.
- **History** hiển thị các phiên đồng hồ đã hoàn tất và các buổi nhập tay. Có thể gắn lại môn, việc và ghi chú cho cả phiên cũ của thành phố chính. Một ngày streak cần 60 phút từ các phiên mới hoặc thời gian nhập trong ngày theo giờ địa phương. Nhập bù cập nhật thống kê. Phần thưởng tự cộng vào ví một lần ở mỗi mốc 1, 2, 3, 5, 7, 10, 14, 21, 30, 45, 60 và 90 ngày. Huy chương MINI hiển thị số ngày liên tiếp hiện tại. Màu viền và huy chương theo mốc cao nhất đã mở. Từ mốc 14 ngày, viền dày hơn.
- Tinh linh đổi màu ngay khi tổng thời gian học trong ngày chạm mốc, gồm thời gian đã lưu và phần đã học của phiên đang chạy. Qua 0 giờ địa phương, thời gian tích lũy tính lại từ đầu. Các mốc 0, 30, 60, 180, 270 và 360 phút lần lượt có màu vàng, đỏ, tím, lam, xanh lá và trắng.
- Trên cả Mini và Study, tinh linh liếc mắt, nheo mắt và cười nhếch mép. Sáu ngọn lửa dùng sprite 32×32 pixel từ [Pixel Art Fire Asset Pack 2 của Devkidd](https://devkidd.itch.io/pixel-fire-asset-pack-2). PitoRealm nới rộng thân lửa lam và trắng. Khi nghỉ, tinh linh nằm trên gối mây, thở nhẹ và thả từng chữ Z bay lên.
- Phiên tùy chỉnh phải chạy đủ thời lượng. Phiên tự do tính các khối hoàn tất từ lớn xuống nhỏ, mỗi 180 phút được 1 vàng, 60 phút được 1 bạc và 30 phút được 1 đồng. Phút dư dưới 30 không đổi thành xu. **Hỗ trợ tập trung** có thể tạm dừng tích thời gian khi ứng dụng trong danh sách đang ở phía trước. Nhận diện theo tên tiến trình trên máy; nếu chọn trình duyệt thì áp dụng cho cả trình duyệt, kể cả trang học.
- Trong **Ví → Đổi xu**, chọn vàng sang bạc hoặc bạc sang đồng. Bảng hiện số xu nhận và số dư dự kiến trước khi xác nhận. Nút **Dùng tối đa** điền lượng xu có thể đổi.
- Mỗi lần mở một thành phố trên desktop. Mở lần hai với cùng tệp sẽ bật bảng của bản đang chạy. Tại khay hệ thống, dùng **Đổi thành phố** để chọn bản. Đóng bảng chỉ ẩn bảng, timer và thành phố vẫn chạy.

## Bản đồ và kỷ nguyên

Mỗi kỷ nguyên có một phong cảnh trải theo chiều rộng màn hình. Phố cổ điển có nền riêng với tháp đồng hồ. Khung xem ô đất hiển thị một phần phong cảnh cùng kỷ nguyên.

Mỗi ô đất cần được mua. Giá là 1 đồng mỗi ô ở tám ô đầu rồi tăng 1 đồng sau mỗi nhóm tám ô. Công trình rộng chiếm các ô liền nhau. Công trình thuộc kỷ nguyên trước vẫn dùng được sau khi tiến cấp.

Thành phố mới bắt đầu với 0 dân. Save cũ giữ số dân phiên bản trước đã hiển thị khi cập nhật. Giá tuyển dân dùng xu có sẵn trong ví đồng.

Dân đi dạo, dừng nghỉ, chạy và gặp nhau trên phố. Trong biến cố, thú lao vào mục tiêu, quân bao vây dùng xe phá cổng, nhóm cướp tiến vào từ ngoài phố và đĩa bay tấn công từ trên cao. Đồn cảnh sát Hiện đại điều xe tới hiện trường rồi cho hai cảnh sát xuống xe. Bộ chỉ huy dùng trực thăng và nhà chứa Tương lai điều drone.

| Kỷ nguyên | Giới hạn đất | Công trình nguyên vẹn để lên kỷ nguyên tiếp theo | Phí tiến cấp |
|---|---:|---|---|
| Nguyên thủy | 8 | Lều da, bếp lửa chung, chòi canh gỗ | 3 đồng |
| Đồ đá | 14 | 2 nhà đá, xưởng đẽo đá, bãi voi ma mút | 4 đồng + 1 bạc |
| Đồ đồng | 21 | 2 nhà gạch đất, lò đúc đồng, cổng thành đồng | 5 đồng + 2 bạc |
| Trung cổ | 30 | 2 nhà khung gỗ, cối xay nước, thành lũy | 6 đồng + 3 bạc |
| Công nghiệp | 42 | 2 dãy nhà công nhân, nhà máy điện than, doanh trại bộ binh, hầm trú ẩn | 8 đồng + 4 bạc + 1 vàng |
| Hiện đại | 58 | 2 cao ốc dân cư, nhà máy điện dầu khí, bộ chỉ huy, trạm sơ tán | 10 đồng + 5 bạc + 2 vàng |
| Tương lai | 72 | Kỷ nguyên cuối | — |

| Biến cố | Báo trước | Từ lúc bắt đầu đến khi có thể phá hoại | Cách ít nhất giữa hai lần hư hại trên cùng công trình | Kéo dài tối đa |
|---|---:|---:|---:|---:|
| Đột kích nhẹ | 6 giờ | 1 giờ | 1 giờ | 6 giờ |
| Đột kích vừa | 12 giờ | 1 giờ | 1 giờ | 10 giờ |
| Đột kích nặng | 24 giờ | 1 giờ | 1 giờ | 16 giờ |
| Bạo động | 45 phút | 30 phút | 40 phút | 8 giờ |

Mọi mốc ở bảng tính theo giờ thực. Đột kích nhẹ, vừa và nặng có thể đánh hỏng tối đa 2, 4 và 8 công trình. Người chơi vẫn học để lấy xu, xây, sửa nhà, nạp điện và mua tiếp tế trong biến cố. Chốt mới và tiếp tế được tính vào lượt mô phỏng tiếp theo, mỗi lượt cách 10 phút. Một công trình đi qua năm mức **Nguyên vẹn → Hư → Hư nặng → Sắp sập → Phế tích** và được sửa từng mức. Công trình bị tấn công liên tục có thể sập sớm nhất sau 4 giờ kể từ khi đột kích bắt đầu. Khi còn điện, cửa sổ hắt quầng sáng ra xung quanh.

Dân chạy vào nhà hoặc nơi trú ẩn khi có đột kích. Sau 45 phút gián đoạn vì thiếu nhiên liệu hoặc mất điện, thành phố cảnh báo bạo động. Từ mốc 90 phút, một số cư dân đang đi trên phố tiến tới các căn nhà. Thiệt hại đầu tiên có thể xuất hiện sau 2 giờ gián đoạn, và nhà có thể sập sớm nhất ở mốc 4 giờ. Khôi phục dịch vụ dừng hoặc ngăn bạo động. Khi tải biến cố đang diễn ra từ bản cũ, game cấp lại thời gian cảnh báo và giữ thiệt hại đã có.

Trước Công nghiệp, 3 xu đồng mua một gói nhiên liệu. Nguyên thủy và Đồ đá dùng củi, Đồ đồng dùng than củi, Trung cổ dùng dầu đèn. Thành phố có một điểm sản xuất nhiên liệu và có thể nâng cấp nó từ bãi gom củi lên trại đốn củi, lò than củi rồi xưởng ép dầu đèn. Nguồn tại chỗ đáp ứng một phần hoặc toàn bộ nhu cầu và kho bổ sung phần thiếu.

Từ Công nghiệp, 3 xu đồng mua 1.440 đơn vị điện (EU) vào kho có sức chứa 5.760 EU. Nhà máy điện than, dầu khí và hạt nhân phát lần lượt 56, 96 và 168 EU/giờ khi nguyên vẹn. Điện tại chỗ có thể đáp ứng 40 EU/giờ đầu tiên và tối đa 75% phần nhu cầu vượt mốc đó. Điện dư của nhà máy không được tích vào kho.

Các công trình cùng dùng tài nguyên của kỷ nguyên hiện tại. Phần dự trữ giữ nguyên giá trị tính theo số gói khi đổi tài nguyên. Công trình đời cũ giảm 20% mức tiêu thụ cho mỗi kỷ nguyên chênh lệch, với mức tối thiểu 40% trước khi làm tròn. Tab **Services** hiển thị dự trữ, nhu cầu, sản lượng tại chỗ, mức rút từ kho mỗi giờ và thời gian còn lại. Save dùng dự trữ theo giờ được quy đổi theo mức rút tại thời điểm chuyển.

Khi mở một save bốn khu, game sao lưu tệp gốc với đuôi `.classic` rồi nhập công trình, ví, nhật ký và quyền mẫu vào bản đồ chung. Đất dưới công trình nhập được ghi nhận là đã sở hữu. Save trống bắt đầu ở Nguyên thủy. Thành phố cũ đã xây được nhập vào Công nghiệp hoặc Hiện đại theo công trình hiện có. Hai demo cũ vẫn nằm trong các thư mục `demo` và `demo-large`.

## Tích hợp giao diện

Trên bản đồ chung, đọc phần `world` của snapshot để lấy kỷ nguyên, đất, dân số theo loại, điều kiện tiến cấp và trạng thái từng đơn vị của biến cố. Dùng lệnh `buyLand` với `plot` tính từ 0, `advanceEra` để tiến cấp, và `purchaseBuilding` với `districtId: 1`. Dùng `recruitResidents` với `quantity` và `residentKindId` từ `unified.residentKinds`. Khi bỏ qua loại cư dân, lệnh tuyển loại phổ thông của kỷ nguyên hiện tại. Dùng `upgradeBuilding` với `buildingId` và `catalogId` để nâng cấp tại chỗ, hoặc `repairVehicle` để khôi phục một xe. Lệnh `buyUtilityPack` mua tài nguyên của kỷ nguyên hiện tại. Đọc `world.fuelReserve` hoặc `world.powerGrid` để hiển thị dự trữ và mức sử dụng. Gọi `catalog` để đọc `unified.eras`, `unified.catalog`, `unified.events`, `unified.fuel` và `unified.powerGrid`. Các mục theo khu bên dưới dùng cho chế độ classic.

### Ứng dụng C# hoặc WPF

Thêm project reference tới `src/PitoRealm.Core/PitoRealm.Core.csproj`. Tạo một `PitoRealmEngine` theo vòng đời ứng dụng. Giữ engine chạy khi người dùng ẩn dải phố hoặc đóng bảng điều khiển. Nối `RunBackgroundAsync` với token hủy của ứng dụng. Khi thoát, hủy vòng lặp, chờ task rồi giải phóng engine.

```csharp
using PitoRealm.Core;

using var engine = new PitoRealmEngine(EngineOptions.ForLocalUser());
using var shutdown = new CancellationTokenSource();
Task background = engine.RunBackgroundAsync(shutdown.Token);
try
{
    CitySnapshot before = engine.GetSnapshot(interaction: true);
    string operationId = Guid.NewGuid().ToString("N");
    CommandResult result = engine.Execute(new StartFocus(30), operationId);
    CitySnapshot after = engine.GetSnapshot();
    // Giữ result.EntityId làm ID phiên. Dùng dữ liệu snapshot để cập nhật giao diện.
}
finally
{
    shutdown.Cancel();
    await background;
}
```

- Gọi `GetSnapshot(interaction: true)` khi người chơi mở bảng. Khi đọc trạng thái định kỳ, dùng `GetSnapshot()`. Cờ tương tác cho phép hệ thống công bố một cảnh báo đã đến mốc. Bắt đầu hoặc hoàn thành phiên cũng có thể công bố cảnh báo.
- Dùng `ActiveFocus.RemainingMilliseconds` cho timer. `LastFocus` chứa kết quả gần nhất. Lịch sử `focus_completed`, `focus_cancelled` và `focus_interrupted` chứa từng phiên, cùng biến động số dư.
- Cập nhật ví từ `Wallet`. `HistoryVersion` tăng khi có bản ghi mới. `GetHistory(beforeSequence, limit)` trả lịch sử từ mới đến cũ, với `beforeSequence` loại trừ chính số thứ tự đã truyền. Dùng số thứ tự cuối làm con trỏ trang sau. Chỉ chuyển snapshot thành UI sau khi lệnh trả về.
- Đọc `Rules.Catalog`, `Rules.Districts`, `Rules.Incidents` và `Rules.RepairPrice` để hiển thị thông tin. `DistrictRule.OpeningPrice` của K2–K4 đã gồm 1 đồng mua gói điện nước đầu. Vật phẩm có `Purchasable = false` là trạm nguồn có sẵn.
- Vẽ đường theo `DistrictView.Lots`. Ô xây đánh số từ **0**. Dùng `Lot` và `Lots` để đặt hình công trình, `Condition` cho phiên bản nguyên vẹn, hư hoặc phế tích, `Operational` cho trạng thái đang hoạt động. `Lot = null` là một vị trí hỗ trợ của khu. Hai trạm nguồn có ID như `K2/basic_power` và `K2/basic_water`. `HighlightUntil` là thời hạn hiệu ứng đèn Tháp Bình Minh sau phiên học.
- Dùng `PendingIncident` cho giờ cảnh báo và danh sách mục tiêu. `Forecast` là dự đoán theo trang bị hiện tại. `LastIncident` cùng bản ghi `incident_finished` là kết quả đã lưu. Hàng đợi hiển thị báo cáo chi tiết sau phiên có thể dựa trên `ActiveFocus`.
- Dùng một `operationId` mới cho mỗi thao tác. Gửi lại cùng ID và nội dung trả kết quả trước đó. Cùng ID với nội dung khác trả `operation_conflict`. Để thử lại một thao tác đã bị từ chối sau khi đổi điều kiện, tạo ID mới.

### Giao diện dùng công nghệ khác

Chạy `PitoRealm.Host` dưới dạng tiến trình con cục bộ. Lệnh `serve` đọc một object JSON mỗi dòng từ stdin và trả một object JSON mỗi dòng qua stdout. Mỗi yêu cầu dùng `id` dạng chuỗi. Đóng stdin để dừng tiến trình. Với bản đóng gói, chạy DLL đã build hoặc exe đã publish để stdout chỉ chứa phản hồi.

```powershell
dotnet run --project src/PitoRealm.Host --no-build -- serve --db 'C:\path\city.db'
```

```jsonl
{"id":"catalog","method":"catalog"}
{"id":"open-panel","method":"snapshot","interaction":true}
{"id":"start","method":"command","operationId":"start-focus-93d6","command":{"type":"startFocus","minutes":30}}
{"id":"poll","method":"snapshot"}
{"id":"ledger","method":"history","limit":20}
```

`ok` ở ngoài cho biết yêu cầu JSON hợp lệ. Với lệnh hợp lệ, kiểm tiếp `result.success` và `result.code`. Một lần mua thiếu tiền có thể trả `ok: true`, `result.success: false`, `result.code: "insufficient_coins"`. Máy in lỗi khởi động hoặc lỗi dữ liệu ra stderr. Trạng thái trong JSON dùng camelCase và enum dạng chuỗi.

| Lệnh JSON `type` | Tham số |
|---|---|
| `startFocus`, `cancelFocus` | `minutes` là 30, 60 hoặc 180. Hủy dùng `sessionId` lấy từ kết quả bắt đầu hoặc snapshot |
| `convertCoins` | `from`, `to`, `amount`. Các cặp là gold → silver hoặc silver → copper |
| `openDistrict` | `districtId` |
| `purchaseBuilding` | `catalogId`, `districtId`, `lot` nếu có ô xây. Bản nâng cấp mua qua ID của bản nâng |
| `moveBuilding` | `buildingId`, `lot` mới trong cùng khu |
| `demolishBuilding`, `repairBuilding` | `buildingId` |
| `placeBlueprint` | `entitlementId`, `districtId`, `lot` |
| `buyUtilityPack`, `resumeDistrict` | `districtId`. Lệnh resume dùng phần dự trữ còn lại đã giữ khi khu chuyển ngủ |
| `buySupplies` | `districtId`, `quantity` mặc định 1 |
| `setAutoTopUp` | `enabled` |

Các lỗi thường gặp gồm `focus_already_running`, `item_locked`, `district_locked`, `lot_occupied`, `lot_out_of_range`, `capacity_exceeded`, `insufficient_coins`, `reserve_limit`, `supply_limit`, `requires_intact_base` và `utilities_required`. Lấy snapshot mới sau bất kỳ thao tác nào có thể trùng với mốc mô phỏng. Bộ đếm và dự đoán là dữ liệu đọc, còn giao dịch mua tự kiểm tra lại số dư và vị trí.

## Các quyết định trong bản lõi

- Lưu SQLite cục bộ. Trạng thái thành phố nằm trong một snapshot có phiên bản, với nhật ký biến động và biên nhận lệnh ở hai bảng riêng. Thay đổi trạng thái, số dư và biên nhận được commit cùng giao dịch. Bản đồ có tối đa bốn khu và tám ô mỗi khu, phù hợp với cách lưu này. Cơ chế cấp xu nhận đúng thời lượng theo bộ đếm, dựa trên người dùng tự chọn bắt đầu và hoàn thành việc học.
- Trên Windows, thời lượng phiên dùng bộ đếm thời gian thức. Sleep và hibernate không cộng thời lượng. Tắt tiến trình trước khi hoàn tất giao dịch thì phiên trở thành gián đoạn khi mở lại. Thành phố dùng UTC và khi mở lại tính hết hạn, suy tàn và cảnh báo đã công bố theo thứ tự thời gian. Cảnh báo mới có đủ 24 giờ từ lúc công bố.
- Khu đã trả phí giữ phần dự trữ còn lại khi chuyển ngủ. Khi khôi phục, sửa nguồn điện nước trước, rồi dùng `resumeDistrict` nếu còn dự trữ hoặc nạp một gói mới. Cửa sổ khôi phục tối đa 72 giờ. Sau khi có điện nước, sửa hoặc dựng nhà đầu tiên để khu hoạt động lại.
- Đợt robot lớn có thể làm hư nguồn điện, nguồn nước hoặc trạm nâng công suất. Khi mất nguồn, nhà thường cần dịch vụ được khôi phục trước lúc sửa. Trạm nguồn, hạ tầng và điểm phòng vệ sửa được khi mất điện nước. Dỡ trạm nâng chỉ hợp lệ khi tải công trình đã về mức cơ bản. Quyền mẫu vàng giữ được sau khi tháo dỡ và chỉ gắn với một công trình hiện hữu.
- Các ca chạy dùng đồng hồ giả và SQLite thật. Mỗi ca dùng tệp lưu riêng. Có kịch bản 28 ngày, mốc hủy đúng giờ, đổi tiền, mua trùng ô, dự trữ và suy tàn, cảnh báo theo seed, tiếp tế quân đội, hư nguồn và dựng lại khu. Nhịp chơi và mức phí là cấu hình để playtest.

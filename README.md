# PitoRealm

<img src="docs/images/logo.png" width="112" alt="Logo PitoRealm, ngọn lửa pixel màu vàng trên nền xanh đậm">

PitoRealm là ứng dụng học tập và xây thành phố pixel cho Windows. Dùng timer để ghi lại thời gian học và kiếm xu. Dùng xu để mở đất, dựng công trình và phát triển thành phố trên dải phố sát taskbar.

## Cài đặt

1. Tải gói ZIP cho Windows x64 từ [GitHub Releases](https://github.com/PitoPotato/PitoRealm/releases/latest).
2. Giải nén toàn bộ ZIP vào một thư mục cố định rồi mở `PitoRealm.Desktop.exe`. Bản Windows x64 đã kèm .NET Runtime.
3. Bấm **MINI** trên dải phố để mở đồng hồ thu gọn. Menu chuột phải của biểu tượng PitoRealm trong khay hệ thống cũng có **Mini study timer** và **Open study dashboard**.

Để mở Mini Timer ngay khi khởi động ứng dụng, chạy `PitoRealm.Desktop.exe --mini-timer`. Để ứng dụng chạy khi đăng nhập Windows, tạo shortcut trỏ tới EXE trong thư mục `shell:startup` và thêm `--background` vào cuối trường **Target**.

Cơ sở dữ liệu mặc định nằm ở `%LOCALAPPDATA%\PitoRealm\city.db`. Khi cập nhật, thoát PitoRealm từ khay hệ thống và sao lưu tệp lưu trước khi chạy bản mới. Bản 1.6.0 dùng dữ liệu thành phố v7. Lần mở đầu tiên tính phần nhiên liệu và điện đã dùng theo quy tắc cũ đến lúc cập nhật rồi giữ nguyên giá trị phần còn lại theo số gói. Lương thực bắt đầu tính từ lúc cập nhật. Thành phố đang có dân nhận một gói duy nhất. Xe công cộng vẫn thuộc hệ thống cũ và gara cá nhân bắt đầu trống. Khi quay về bản cũ, dùng bản sao lưu được tạo trước khi mở save bằng bản mới. Có thể chuyển sang thành phố demo trong menu **Switch city** để thử tính năng trên tệp lưu riêng.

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
dotnet run --project tests/PitoRealm.Desktop.Scenarios
dotnet run --project tests/PitoRealm.E2E
dotnet run --project src/PitoRealm.Host -- catalog
dotnet run --project src/PitoRealm.Host -- snapshot
```

### Kiểm thử

- `tests/PitoRealm.Scenarios` kiểm tra lõi mô phỏng, tiền tệ, học tập và biến cố.
- `tests/PitoRealm.Desktop.Scenarios` dựng các bảng WPF và dải phố trong bộ nhớ, rồi so ảnh `--preview` với `tests/PitoRealm.Desktop.Scenarios/Baselines/preview-sheet.png` từng điểm ảnh. Khi đổi hình vẽ có chủ ý, chạy lại với `-- --update-baselines` và commit ảnh mới. Nếu ảnh lệch, test ghi `preview-actual.png` và `preview-diff.png` vào thư mục được truyền làm tham số đầu tiên. Điểm ảnh khác nhau tô màu hồng.
- `tests/PitoRealm.E2E` mở `PitoRealm.Desktop.exe --test` thật và bấm qua UI Automation (FlaUI): mở bảng từ lần mở thứ hai, chạy rồi kết thúc một diễn tập, bắt đầu rồi Save & end một phiên học, sau đó kiểm tra phiên đã nằm trong tệp lưu. Test dùng một `PITOREALM_HOME` tạm nên không chạm thành phố đang chơi và chạy được song song với nó. Khi lỗi, ảnh chụp cửa sổ được ghi vào thư mục truyền làm tham số.
- Biến môi trường `PITOREALM_HOME` chuyển toàn bộ tệp lưu mặc định, kể cả các bản demo, sang thư mục khác.
- GitHub Actions (`.github/workflows/ci.yml`) chạy build và cả ba bộ trên `windows-latest` cho mọi pull request và mọi lần đẩy lên `main`. Khi lỗi, ảnh chụp và ảnh lệch được tải lên thành artifact.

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

Trong mục **Biến cố** của demo, chọn mức đột kích hoặc bạo động rồi bấm **Chạy diễn tập**. Diễn tập chạy trên bản sao trong bộ nhớ với 6 giây cảnh báo. Mỗi lượt 10 phút của biến cố thật được chạy trong 1 giây, nên diễn tập kết thúc giống biến cố thật. Diễn tập đột kích nặng dài 96 giây. Dùng **Kết thúc diễn tập** để trở về thành phố đang lưu.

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
- Trong **Settings → Study timer**, mặc định cứ 45 phút học thì nghỉ 15 phút. Với **Automatic breaks**, nút **Skip break** bỏ lượt nghỉ hiện tại và học tiếp. Với **Accumulate break time**, dùng **Take break** khi có phút nghỉ và **Resume study** để giữ lại phần chưa dùng. Bật **Wait for me to resume when a break ends** để đồng hồ chờ bạn bấm học tiếp sau khi hết giờ nghỉ. Phút nghỉ tích lũy chỉ dùng trong phiên đang chạy. Phiên kết thúc thì phần chưa dùng mất, và phiên mới bắt đầu với 0 phút nghỉ. Thời gian nghỉ dừng bộ đếm học và không được tính thưởng.
- **Pause when I’m away for 5 minutes** (bật sẵn, ngay trên mục Focus guard ở tab **Timer**) dừng phiên khi không có thao tác bàn phím hay chuột trong 5 phút. Đồng hồ tính từ lúc bạn rời máy nên 5 phút đó không được tính, và chạy lại ngay khi bạn chạm phím hoặc chuột. Tắt tùy chọn này khi học bằng sách giấy.
- Dùng **Save & end** ở Mini hoặc Study để lưu số phút đã học và nhận xu theo mốc thực tế, kể cả khi chưa đạt mục tiêu đếm ngược. **Discard session** bỏ phiên. Phiên dưới 1 phút không được lưu vào lịch sử và không có xu. Tóm tắt trong **Timer** và **History** ghi giờ học, giờ nghỉ đã dùng, số dư nghỉ lúc kết thúc và xu của timer.
- Trong **Plan**, tạo môn và đầu việc. Thêm số phút mục tiêu cùng hạn chót để thấy số phút cần học hôm nay và dự kiến mỗi ngày từ ngày mai. Thời lượng học vượt kế hoạch hôm nay giảm số phút cần chia cho những ngày còn lại.
- Trong **Progress**, chọn **Today**, **Last 7 days** hoặc **This week** để xem tổng thời lượng và tỷ lệ theo môn. Bấm vào một môn hoặc cột ngày để mở các phiên tương ứng trong **History**. **Study calendar** hiển thị thời gian học từng ngày trong 12 tháng gần nhất. Rê chuột lên ô để xem thời lượng hoặc bấm để mở lịch sử của ngày đó. Mục tiêu tuần tính từ thứ Hai đến Chủ nhật và mặc định là 150 phút.
- **History** hiển thị các phiên đồng hồ đã hoàn tất và các buổi nhập tay. Có thể gắn lại môn, việc và ghi chú cho cả phiên cũ của thành phố chính. Một ngày streak cần 60 phút từ các phiên đồng hồ trong ngày theo giờ địa phương. Thời gian nhập tay chỉ dùng để theo dõi tiến độ: nó hiện trong lịch sử và thống kê nhưng không tính vào streak, không mở mốc thưởng và không cho xu. Khi mở bằng bản này, save cũ ngừng tính các buổi nhập tay vào streak; xu đã nhận vẫn giữ nguyên. Phần thưởng tự cộng vào ví một lần ở mỗi mốc 1, 2, 3, 5, 7, 10, 14, 21, 30, 45, 60 và 90 ngày. Sau mốc 90 ngày, cứ mỗi 7 ngày liên tiếp được thêm 1 bạc và mỗi 30 ngày được thêm 1 vàng. Khi đứt chuỗi rồi xây lại, mỗi mốc đã mở trả lại 50% giá trị (làm tròn xuống, tối thiểu 1 đồng), mỗi mốc tối đa một lần trong 30 ngày. Đạt mục tiêu tuần bằng phút học qua đồng hồ thì nhận một thẻ giữ chuỗi, mỗi tuần một thẻ, giữ tối đa 2. Mỗi thẻ che một ngày bị lỡ sau ngày nhận thẻ: chuỗi được giữ nhưng ngày đó không được cộng. Nếu số ngày lỡ nhiều hơn số thẻ thì chuỗi đứt và thẻ được giữ lại. Huy chương MINI hiển thị số ngày liên tiếp hiện tại. Màu viền và huy chương theo mốc cao nhất đã mở. Từ mốc 14 ngày, viền dày hơn.
- Tinh linh đổi màu ngay khi tổng thời gian học trong ngày chạm mốc, gồm thời gian đã lưu và phần đã học của phiên đang chạy. Qua 0 giờ địa phương, thời gian tích lũy tính lại từ đầu. Các mốc 0, 30, 60, 180, 270 và 360 phút lần lượt có màu vàng, đỏ, tím, lam, xanh lá và trắng.
- Trên cả Mini và Study, tinh linh liếc mắt, nheo mắt và cười nhếch mép. Sáu ngọn lửa dùng sprite 32×32 pixel từ [Pixel Art Fire Asset Pack 2 của Devkidd](https://devkidd.itch.io/pixel-fire-asset-pack-2). PitoRealm nới rộng thân lửa lam và trắng. Khi nghỉ, tinh linh nằm trên gối mây, thở nhẹ và thả từng chữ Z bay lên.
- Phiên tùy chỉnh phải chạy đủ thời lượng. Phiên tự do tính các khối hoàn tất từ lớn xuống nhỏ, mỗi 180 phút được 1 vàng, 60 phút được 1 bạc và 30 phút được 1 đồng. Phút dư dưới 30 không đổi thành xu. **Hỗ trợ tập trung** có thể tạm dừng tích thời gian khi ứng dụng trong danh sách đang ở phía trước. Nhận diện theo tên tiến trình trên máy; nếu chọn trình duyệt thì áp dụng cho cả trình duyệt, kể cả trang học.
- Trong **Ví → Đổi xu**, chỉ đổi xuống theo tỷ giá **1 vàng → 4 bạc** và **1 bạc → 3 đồng**. Mỗi lần xây nhà, nâng cấp hay lên đời phải có đủ từng mệnh giá được niêm yết. Bảng hiện số xu nhận và số dư dự kiến trước khi xác nhận. Nút **Dùng tối đa** điền lượng xu có thể đổi.
- Mỗi lần mở một thành phố trên desktop. Mở lần hai với cùng tệp sẽ bật bảng của bản đang chạy. Tại khay hệ thống, dùng **Đổi thành phố** để chọn bản. Đóng bảng chỉ ẩn bảng, timer và thành phố vẫn chạy.

## Bản đồ và kỷ nguyên

Mỗi kỷ nguyên có một phong cảnh trải theo chiều rộng màn hình. Phố cổ điển có nền riêng với tháp đồng hồ. Khung xem ô đất hiển thị một phần phong cảnh cùng kỷ nguyên.

Mỗi ô đất cần được mua. Giá là 1 đồng mỗi ô ở tám ô đầu rồi tăng 1 đồng sau mỗi nhóm tám ô. Công trình rộng chiếm các ô liền nhau. Công trình thuộc kỷ nguyên trước vẫn dùng được sau khi tiến cấp.

Thành phố mới bắt đầu với 0 dân. Save cũ giữ số dân phiên bản trước đã hiển thị khi cập nhật. Giá tuyển dân dùng xu có sẵn trong ví đồng.

Dân đi dạo, dừng nghỉ, chạy và gặp nhau trên phố. Trong biến cố, thú lao vào mục tiêu, quân bao vây dùng xe phá cổng, nhóm cướp tiến vào từ ngoài phố và đĩa bay tấn công từ trên cao. Đồn cảnh sát Hiện đại điều xe tới hiện trường rồi cho hai cảnh sát xuống xe. Bộ chỉ huy dùng trực thăng và nhà chứa Tương lai điều drone.

### Xe cá nhân

Vào **City → Residents → Vehicles** để mua xe, xem trước, đổi màu và chọn người lái. Từ Nguyên thủy đến Tương lai, mỗi đời mở thêm một mẫu với giá lần lượt 1, 2, 2, 3, 4, 6 và 8 đồng. Mỗi mẫu mua một lần, giữ qua các đời và chỉ dùng để đi lại hoặc sưu tầm. Chuyến đi miễn phí.

Ghim tối đa bốn xe, kéo thả giữa hai xe đã ghim hoặc dùng nút lên và xuống để sắp thứ tự ưu tiên. Chọn luân phiên, chỉ đỗ hoặc chỉ định cư dân. Khi chuyển người lái, xe cũ trở về chế độ đỗ. Cất xe vẫn giữ màu và người lái. Nếu mất người lái, xe vẫn thuộc bộ sưu tập. Khi phố hẹp hoặc có biến cố, một số xe có thể tạm ẩn. Phí sửa 1 đồng chỉ áp dụng cho xe công cộng.

### Lương thực

Vào **City → Services → Food** để xem dự báo, mua thực phẩm hoặc chọn công trình. Mỗi đời mở một cơ sở sản xuất và một kho riêng. Có thể xây nhiều cơ sở hoặc kho. Chi phí nâng cấp bằng giá công trình đích cùng chức năng. Khẩu phần tính theo đời xuất thân của từng người, kể cả người ngoài khung hình.

| Kỷ nguyên | Suất/người/giờ | Sản lượng/giờ | Giá cơ sở (đồng) | Sức chứa mỗi kho | Giá kho (đồng) | Suất/gói |
|---|---:|---:|---:|---:|---:|---:|
| Nguyên thủy | 1,0 | 6 | 2 | 864 | 1 | 288 |
| Đồ đá | 1,2 | 12 | 3 | 1.728 | 2 | 576 |
| Đồ đồng | 1,4 | 24 | 4 | 3.456 | 2 | 1.152 |
| Trung cổ | 1,6 | 48 | 5 | 6.912 | 3 | 2.304 |
| Công nghiệp | 1,8 | 96 | 6 | 13.824 | 4 | 4.608 |
| Hiện đại | 2,0 | 192 | 8 | 27.648 | 5 | 9.216 |
| Tương lai | 2,2 | 384 | 10 | 55.296 | 6 | 18.432 |

- Chợ bán 1–4 gói mỗi lần, mỗi gói 1 đồng. Ngoài các kho, thành phố có chỗ cho một gói mua trực tiếp. Chỉ kho mới giữ được sản lượng dư. Kho hỏng vẫn giữ phần vượt sức chứa. Phải dùng bớt trước khi dỡ kho nếu lượng hiện có vượt giới hạn mới.
- Thành phố trống ngừng sản xuất. Lần tuyển đầu nhận tối đa một gói miễn phí trong giới hạn còn trống. Mỗi lần tuyển cần đủ ăn cho ít nhất một giờ sau khi thêm dân.
- **Sản xuất và ăn diễn ra theo thời gian thực**, kể cả khi thoát app hoặc tắt máy. Khi hết đồ ăn và sản lượng thiếu, đồng hồ cứu đói chạy trong lúc app đang mở, kể cả chạy ở khay hệ thống. Khi thoát, khóa máy, ngủ hoặc ngủ đông, đồng hồ tạm dừng. Nếu còn 2 giờ lúc thoát thì khi mở lại vẫn còn 2 giờ.
- **Mỗi 5 giờ thiếu ăn trong app**, thành phố mất 10% dân hiện có, làm tròn lên. Tính lại nhu cầu ngay và chỉ bắt đầu đợt mới nếu còn thiếu. Đủ bù phần thiếu một giờ hoặc tự sản xuất đủ sẽ đặt lại đồng hồ. Lượng ít hơn chỉ tạm dừng trong thời gian còn thức ăn.
- Khay hệ thống nhắc khi thực phẩm còn khoảng 24 giờ, 6 giờ, khi bắt đầu thiếu và khi còn 1 giờ hoặc 15 phút để cứu dân. Các biến cố khác vẫn dùng lịch riêng.

### Tiến cấp

Mở **Eras** để xem các điều kiện còn thiếu. Giờ học tích lũy từ đồng hồ, giữ qua các đời. Cư dân phải có đủ chỗ ở. Chỉ tính công trình và chỗ trú nguyên vẹn. Tỷ lệ tự cấp tính trên nhiên liệu hoặc điện thực dùng tại chỗ. Kho cần đủ bù phần thiếu trong **72 giờ**. Tự cấp đủ thì điều kiện dự trữ tự đạt.

| Đời hiện tại | Đất cần / tối đa | Giờ học | Dân | Chỗ trú | Tự cấp | Công trình cần giữ | Phí lên đời (vàng / bạc / đồng) |
|---|---:|---:|---:|---:|---:|---|---|
| Nguyên thủy | 4 / 8 | 6 | 2 | 0 | 60% | Lều da, bếp lửa chung, chòi canh gỗ | 0 / 0 / 3 |
| Đồ đá | 9 / 14 | 24 | 6 | 4 | 70% | 2 nhà đá, xưởng đẽo đá, bãi voi ma mút | 0 / 4 / 5 |
| Đồ đồng | 15 / 21 | 60 | 12 | 8 | 75% | 2 nhà gạch đất, lò đúc đồng, cổng thành đồng | 1 / 7 / 6 |
| Trung cổ | 22 / 30 | 120 | 20 | 12 | 80% | 2 nhà khung gỗ, cối xay nước, thành lũy | 2 / 12 / 6 |
| Công nghiệp | 32 / 42 | 230 | 32 | 24 | 85% | 2 dãy nhà công nhân, nhà máy điện than, doanh trại bộ binh, hầm trú ẩn | 2 / 22 / 12 |
| Hiện đại | 44 / 58 | 366 | 52 | 40 | 90% | 2 cao ốc dân cư, nhà máy điện dầu khí, bộ chỉ huy, trạm sơ tán | 5 / 30 / 15 |
| Tương lai | tối đa 72 | — | — | — | — | Kỷ nguyên cuối | — |

Từ thành phố mới, các công trình bắt buộc cần 12 vàng và phí lên đời cần thêm 10 vàng. Giữ 22 trong 25 vàng thưởng chuỗi 90 ngày là đủ cho phần vàng bắt buộc nếu không xây lại. Thưởng lặp lại sau mốc 90 ngày cho thêm 5 vàng và 22 bạc trong 245 ngày học liên tục. **Wallet** nhắc số vàng cần giữ. Mỗi phiên học 180 phút mang lại thêm 1 vàng. Học 2 giờ mỗi ngày cần ít nhất 183 ngày để đạt 366 giờ, còn thời gian thực tế phụ thuộc vào xây dựng và chi tiêu.

### Biến cố và dịch vụ

Thành phố mới nhận cảnh báo định kỳ đầu tiên sau 7 ngày có dân. Sau mỗi đợt định kỳ, phải qua đủ 14 ngày thực và học thêm 28 giờ mới có cảnh báo kế tiếp. Bạo động do thiếu dịch vụ có lịch riêng.

| Biến cố | Báo trước | Từ lúc bắt đầu đến khi có thể phá hoại | Cách ít nhất giữa hai lần hư hại trên cùng công trình | Kéo dài tối đa |
|---|---:|---:|---:|---:|
| Đột kích nhẹ | 6 giờ | 1 giờ | 1 giờ | 6 giờ |
| Đột kích vừa | 12 giờ | 1 giờ | 1 giờ | 10 giờ |
| Đột kích nặng | 24 giờ | 1 giờ | 1 giờ | 16 giờ |
| Bạo động | 45 phút | 30 phút | 40 phút | 8 giờ |

Mọi mốc ở bảng tính theo giờ thực. Đột kích nhẹ, vừa và nặng có thể đánh hỏng tối đa 2, 4 và 8 công trình. Người chơi vẫn học để lấy xu, xây, sửa nhà, nạp điện và mua tiếp tế trong biến cố. Chốt mới và tiếp tế được tính vào lượt mô phỏng tiếp theo, mỗi lượt cách 10 phút. Một công trình đi qua năm mức **Nguyên vẹn → Hư → Hư nặng → Sắp sập → Phế tích** và được sửa về nguyên vẹn trong một lần. Phí lần lượt là 1, 1, 2 và 3 đồng theo bốn mức hư hại. Công trình bị tấn công liên tục có thể sập sớm nhất sau 4 giờ kể từ khi đột kích bắt đầu. Khi còn điện, cửa sổ hắt quầng sáng ra xung quanh.

Mỗi chốt quân sự hoặc đồn cảnh sát cử một đơn vị.
- Đơn vị có 4 + điểm phòng thủ máu và 1 + điểm/2 sức đánh. Ví dụ, drone của nhà chứa Tương lai có 12 máu và 5 sức đánh.
- Gói tiếp tế cộng thêm sức đánh như ghi trên gói, kèm 2 máu cho mỗi điểm.
- Khi một đơn vị ngã, chốt còn đứng sẽ cử đơn vị mới sau 1 giờ.
- Lính cổng đồng có thể rời vị trí để đánh.
- Kỷ nguyên Nguyên thủy và Đồ đá gặp 2, 3 và 5 kẻ địch thay cho 3, 5 và 8.
- Mỗi đột kích nhẹ, vừa và nặng làm chết tối đa 1, 2 và 4 cư dân.
- Nơi trú ẩn nhận đủ số chỗ ghi trên bảng.

Với các con số này, một chốt cùng kỷ nguyên chặn được đột kích nhẹ, và hai chốt chặn được đột kích vừa. Từ kỷ nguyên Đồ đá trở đi, ba chốt kèm một gói tiếp tế chặn được đột kích nặng.

Dân chạy vào nhà hoặc nơi trú ẩn khi có đột kích. Sau 45 phút gián đoạn vì thiếu nhiên liệu hoặc mất điện, thành phố cảnh báo bạo động. Từ mốc 90 phút, một số cư dân đang đi trên phố tiến tới các căn nhà. Thiệt hại đầu tiên có thể xuất hiện sau 2 giờ gián đoạn, và nhà có thể sập sớm nhất ở mốc 4 giờ. Khôi phục dịch vụ dừng hoặc ngăn bạo động. Quân đội và cảnh sát ở mọi kỷ nguyên đều ra đối phó bạo động với đủ sức, dù đang mất điện. Họ chỉ đánh người đã đập phá. Khi tải biến cố đang diễn ra từ bản cũ, game cấp lại thời gian cảnh báo và giữ thiệt hại đã có.

Trước Công nghiệp, 3 xu đồng mua một gói nhiên liệu, lần lượt 720, 1.440, 2.880 và 3.600 đơn vị theo đời. Công suất nguồn nguyên vẹn lần lượt là 12, 44, 90 và 136 đơn vị/giờ. Nguyên thủy và Đồ đá dùng củi, Đồ đồng dùng than củi, Trung cổ dùng dầu đèn. Thành phố có một điểm sản xuất nhiên liệu và có thể nâng cấp nó từ bãi gom củi lên trại đốn củi, lò than củi rồi xưởng ép dầu đèn. Nguồn tại chỗ đáp ứng một phần hoặc toàn bộ nhu cầu và kho bổ sung phần thiếu.

Từ Công nghiệp, 3 xu đồng mua 2.880 đơn vị điện (EU) vào kho có sức chứa 11.520 EU. Nhà máy điện than, dầu khí và hạt nhân phát lần lượt 96, 160 và 264 EU/giờ khi nguyên vẹn. Điện tại chỗ có thể đáp ứng 40 EU/giờ đầu tiên và tối đa 90% phần nhu cầu vượt mốc đó. Điện dư của nhà máy không được tích vào kho.

Các công trình cùng dùng tài nguyên của kỷ nguyên hiện tại. Phần dự trữ giữ nguyên giá trị tính theo số gói khi đổi tài nguyên. Công trình đời cũ giảm 20% mức tiêu thụ cho mỗi kỷ nguyên chênh lệch, với mức tối thiểu 40% trước khi làm tròn. Tab **Services** hiển thị dự trữ, nhu cầu, sản lượng tại chỗ, mức rút từ kho mỗi giờ và thời gian còn lại. Save dùng dự trữ theo giờ được quy đổi theo mức rút tại thời điểm chuyển.

Khi mở một save bốn khu, game sao lưu tệp gốc với đuôi `.classic` rồi nhập công trình, ví, nhật ký và quyền mẫu vào bản đồ chung. Đất dưới công trình nhập được ghi nhận là đã sở hữu. Save trống bắt đầu ở Nguyên thủy. Thành phố cũ đã xây được nhập vào Công nghiệp hoặc Hiện đại theo công trình hiện có. Hai demo cũ vẫn nằm trong các thư mục `demo` và `demo-large`.

## Tích hợp giao diện

Trên bản đồ chung, đọc phần `world` của snapshot để lấy kỷ nguyên, đất, dân số theo loại, điều kiện tiến cấp và trạng thái từng đơn vị của biến cố. Dùng lệnh `buyLand` với `plot` tính từ 0, `advanceEra` để tiến cấp, và `purchaseBuilding` với `districtId: 1`. Dùng `recruitResidents` với `quantity` và `residentKindId` từ `unified.residentKinds`. Khi bỏ qua loại cư dân, lệnh tuyển loại phổ thông của kỷ nguyên hiện tại. Dùng `upgradeBuilding` với `buildingId` và `catalogId` để nâng cấp tại chỗ, hoặc `repairVehicle` để khôi phục một xe công cộng. Lệnh `buyUtilityPack` mua tài nguyên của kỷ nguyên hiện tại. Đọc `world.fuelReserve` hoặc `world.powerGrid` để hiển thị dự trữ và mức sử dụng. Gọi `catalog` để đọc `unified.eras`, `unified.catalog`, `unified.events`, `unified.fuel` và `unified.powerGrid`.

Đọc `world.food`, `world.garage` và `world.advancement` cùng `unified.food`, `unified.vehicleModels` và `unified.advancement`. Dùng `buyFoodPack` với `quantity` và `expectedEra` đúng đời hiện tại. Dùng `purchaseVehicle` với `modelId`, `setVehicleDisplay` với `modelIds` theo thứ tự ghim, và `configureVehicle` với `modelId`, `paletteId`, `mode`, `preferredResidentId` và `transferFrom` khi chuyển người lái. Host JSON không đếm thời gian chết đói. Các mục theo khu bên dưới dùng cho chế độ classic.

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

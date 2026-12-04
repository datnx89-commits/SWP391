# ASM_System — Hệ thống Quản lý Bài tập (.NET 10 Clean Architecture)

Dự án phần mềm giáo dục xây dựng trên **.NET 10 (`net10.0`)** theo kiến trúc **Clean Architecture**, kết hợp **ASP.NET Core MVC** (Frontend) và **ASP.NET Core Web API** cùng **SQL Server + Entity Framework Core 10**.

---

## 1. Kiến trúc tổng thể & Chiều phụ thuộc

```text
ASM_System.API ──┐
                 ├──► ASM_System.Application ──► ASM_System.Domain
ASM_System.Web ──┘               ▲                      ▲
        │                        │                      │
        └──────────► ASM_System.Infrastructure ─────────┘
```

- **`ASM_System.Domain`** là tầng lõi, không phụ thuộc vào bất kỳ project nào khác.
- **`ASM_System.Application`** chỉ phụ thuộc `ASM_System.Domain`, định nghĩa các `DTOs` và hợp đồng (`IRepositories`, `IServices`).
- **`ASM_System.Infrastructure`** phụ thuộc `ASM_System.Application` và `ASM_System.Domain`, chịu trách nhiệm làm việc với Database (`AppDbContext`) và implement các interface.
- **`ASM_System.API`** và **`ASM_System.Web`** là tầng trình diễn (Presentation / Entry Point) và cũng là nơi cấu hình **Dependency Injection (DI)** trong `Program.cs`.

---

## 2. Chi tiết từng tầng & Chức năng từng thư mục

### 2.1. `ASM_System.Domain` (Tầng Lõi / Domain Layer)
Chứa các đối tượng cốt lõi biểu diễn dữ liệu và khái niệm nghiệp vụ của hệ thống. Không chứa logic truy vấn DB hay code giao diện.

| Thư mục | Chức năng |
| :--- | :--- |
| `Entities/` | Chứa các class Entity ánh xạ 1-1 với bảng trong SQL Server được sinh tự động bằng EF Core Scaffold (`User`, `Class`, `Assignment`, `Task`, `TimeLog`, `Vote`, `Setting`, ...). |
| `Enums/` | Chứa các kiểu liệt kê (`enum`) dùng chung trong toàn hệ thống (ví dụ: trạng thái tài khoản, trạng thái bài tập, trạng thái task, vai trò...). |

---

### 2.2. `ASM_System.Application` (Tầng Ứng dụng / Contract Layer)
Đóng vai trò cầu nối giữa tầng Giao diện (`API`/`Web`) và tầng Dữ liệu (`Infrastructure`). Tầng này chỉ định nghĩa **cái gì cần làm** (DTO và Interface), không quan tâm bên dưới dùng SQL Server hay thư viện nào.

| Thư mục | Chức năng |
| :--- | :--- |
| `DTOs/` | Chứa các Data Transfer Object (Request/Response DTO, ViewModel dùng truyền dữ liệu). Không trả trực tiếp Entity ra Controller để tránh lộ cấu trúc bảng và lỗi vòng lặp JSON. |
| `Interfaces/IRepositories/` | Chứa các interface quy định các hàm truy xuất dữ liệu xuống DB (ví dụ: `IClassRepository`, `IAssignmentRepository`, `IGenericRepository<T>`). |
| `Interfaces/IServices/` | Chứa các interface quy định các hàm xử lý nghiệp vụ cho Controller gọi (ví dụ: `IClassService`, `IAssignmentService`, `IAuthService`). |

---

### 2.3. `ASM_System.Infrastructure` (Tầng Hạ tầng / Data Access & Implementation)
Chứa toàn bộ phần triển khai kỹ thuật cụ thể: kết nối SQL Server qua EF Core và hiện thực hóa các interface đã khai báo ở `ASM_System.Application`.

| Thư mục | Chức năng |
| :--- | :--- |
| `DbContext/` | Chứa `AppDbContext.cs` — lớp cầu nối của Entity Framework Core quản lý `DbSet<T>` và cấu hình Fluent API ánh xạ với bảng SQL Server. |
| `Implement/Repositories/` | Chứa các class implement `Interfaces/IRepositories/` (ví dụ: `ClassRepository : IClassRepository`). Nơi duy nhất được phép inject `AppDbContext` để viết truy vấn LINQ / SQL (`Where`, `Include`, `Add`, `SaveChangesAsync`). |
| `Implement/Services/` | Chứa các class implement `Interfaces/IServices/` (ví dụ: `ClassService : IClassService`). Thực hiện nghiệp vụ: kiểm tra điều kiện, gọi Repository lấy/lưu dữ liệu, map Entity ⇄ DTO, gửi email hoặc xử lý file. |

---

### 2.4. `ASM_System.API` (Tầng Presentation — Web API)
Cung cấp các RESTful API endpoints (JSON) nếu hệ thống cần phục vụ mobile app, client bên ngoài hoặc tích hợp OpenAPI/Swagger.

| Thư mục / File | Chức năng |
| :--- | :--- |
| `Controllers/` | Nhận HTTP Request (`GET`, `POST`, `PUT`, `DELETE`), gọi Service qua Interface (`IService`) và trả về JSON (`Ok`, `BadRequest`, `NotFound`). |
| `Program.cs` | Điểm khởi chạy của API và là nơi đăng ký **Dependency Injection** (`AddDbContext<AppDbContext>`, `AddScoped<IRepo, Repo>`, `AddScoped<IService, Service>`). |
| `appsettings.json` / `appsettings.Development.json` | Cấu hình chuỗi kết nối SQL Server (`ConnectionStrings:DefaultConnection`) và cấu hình log/môi trường. |

---

### 2.5. `ASM_System.Web` (Tầng Presentation — ASP.NET Core MVC Frontend)
Giao diện web chính của hệ thống theo mô hình **MVC (Model - View - Controller)**.

| Thư mục / File | Chức năng |
| :--- | :--- |
| `Controllers/` | Nhận request từ trình duyệt người dùng, gọi Service qua Interface (`IService`), xử lý `ModelState` và trả về `View(...)` hoặc `RedirectToAction(...)`. |
| `Models/` | Chứa các ViewModel phục vụ riêng cho form và màn hình Razor View (ví dụ: `ErrorViewModel`, `LoginViewModel`). |
| `Services/Interfaces/` và `Services/Implement/` | Chứa hợp đồng và xử lý riêng của Web như cookie đăng nhập, kiểm tra cookie và tạo liên kết email. Nghiệp vụ vẫn nằm trong Application/Infrastructure. |
| `Views/` | Chứa các file giao diện `.cshtml` (Razor Views) và layout dùng chung trong `Views/Shared/_Layout.cshtml`. |
| `wwwroot/` | Chứa các tài nguyên tĩnh của Frontend: CSS (`css/`), JavaScript (`js/`), Bootstrap/jQuery (`lib/`), hình ảnh, `favicon.ico`. |
| `Program.cs` | Điểm khởi chạy của Web MVC, cấu hình pipeline (StaticAssets, Routing, Auth) và đăng ký toàn bộ **DI** (`AddDbContext`, Repositories, Services). |
| `appsettings.json` / `appsettings.Development.json` | Cấu hình `ConnectionStrings:DefaultConnection` và các thiết lập chạy ứng dụng web. |

---

## 3. Luồng đi của Code: `Repository -> Service -> Controller`

Trong dự án, code luôn đi theo một chiều rõ ràng qua **Interface + Dependency Injection** để các tầng không bị dính chặt vào nhau:

```text
  [SQL Server]
       ▲
       │ (EF Core / AppDbContext)
       ▼
  1. Repository  (ASM_System.Infrastructure/Implement/Repositories)
       │  trả về Entity (ASM_System.Domain/Entities)
       ▼
  2. Service     (ASM_System.Infrastructure/Implement/Services)
       │  xử lý nghiệp vụ + chuyển Entity ➔ DTO (ASM_System.Application/DTOs)
       ▼
  3. Controller  (ASM_System.Web/Controllers hoặc ASM_System.API/Controllers)
       │  trả về View(model) hoặc JSON
       ▼
  [Trình duyệt / Client]
```

### Giải thích chi tiết từng bước khi một tính năng chạy

#### Bước 1: Repository (Lớp làm việc với Database)
- **Interface** khai báo ở `ASM_System.Application/Interfaces/IRepositories/IClassRepository.cs`:
  ```csharp
  public interface IClassRepository
  {
      Task<List<Class>> GetAllAsync();
  }
  ```
- **Class thực thi** nằm ở `ASM_System.Infrastructure/Implement/Repositories/ClassRepository.cs`:
  - Inject `AppDbContext` qua constructor.
  - Chỉ làm nhiệm vụ đọc/ghi dữ liệu thuần túy với database và trả về `Entity` (`ASM_System.Domain.Entities`). Không chứa logic kiểm tra nghiệp vụ phức tạp.
  ```csharp
  public class ClassRepository(AppDbContext context) : IClassRepository
  {
      public async Task<List<Class>> GetAllAsync()
          => await context.Classes.AsNoTracking().ToListAsync();
  }
  ```

#### Bước 2: Service (Lớp xử lý nghiệp vụ)
- **Interface** khai báo ở `ASM_System.Application/Interfaces/IServices/IClassService.cs`:
  ```csharp
  public interface IClassService
  {
      Task<List<ClassDto>> GetAllClassesAsync();
  }
  ```
- **Class thực thi** nằm ở `ASM_System.Infrastructure/Implement/Services/ClassService.cs`:
  - Inject `IClassRepository` (qua Interface, **không** inject trực tiếp `AppDbContext` hay class `ClassRepository`).
  - Thực hiện validate dữ liệu, áp dụng business rule (ví dụ: kiểm tra sĩ số lớp, kiểm tra deadline nộp bài, kiểm tra quyền...), sau đó map từ `Entity` sang `DTO` rồi trả lên Controller.
  ```csharp
  public class ClassService(IClassRepository classRepository) : IClassService
  {
      public async Task<List<ClassDto>> GetAllClassesAsync()
      {
          var entities = await classRepository.GetAllAsync();
          return entities.Select(c => new ClassDto
          {
              ClassId = c.ClassId,
              ClassCode = c.ClassCode
          }).ToList();
      }
  }
  ```

#### Bước 3: Controller (Lớp nhận Request & trả Giao diện / API)
- Nằm ở `ASM_System.Web/Controllers/` (MVC) hoặc `ASM_System.API/Controllers/` (API).
- Inject `IClassService` qua constructor (**không** gọi thẳng Repository hay `AppDbContext` từ Controller).
- Controller chỉ nhận input từ người dùng, gọi Service, rồi đưa kết quả vào `View(...)` (MVC) hoặc `Ok(...)` (API).
  ```csharp
  public class ClassesController(IClassService classService) : Controller
  {
      public async Task<IActionResult> Index()
      {
          var model = await classService.GetAllClassesAsync();
          return View(model);
      }
  }
  ```

#### Bước 4: Nối toàn bộ bằng Dependency Injection trong `Program.cs`
Khi người dùng mở trang `/Classes`, ASP.NET Core DI Container nhìn vào `Program.cs` để tự động tạo và ghép các lớp lại với nhau (`Controller` ◄── `Service` ◄── `Repository` ◄── `AppDbContext`):

```csharp
// Trong ASM_System.Web/Program.cs (và ASM_System.API/Program.cs)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IClassRepository, ClassRepository>();
builder.Services.AddScoped<IClassService, ClassService>();
```

> **Quy tắc vàng để team không bị lỗi DI / Circular Dependency:**
> 1. Controller chỉ gọi `IService` (không gọi `IRepository` hay `AppDbContext`).
> 2. Service chỉ gọi `IRepository` (hoặc service hỗ trợ khác theo một chiều, tuyệt đối không để `ServiceA` và `ServiceB` inject vòng lẫn nhau).
> 3. Repository chỉ gọi `AppDbContext`.

---

## 4. Lệnh hữu ích khi làm việc với Solution

### Build & Run
```powershell
cd d:\SWP\Source\ASM_System
dotnet restore
dotnet build
dotnet run --project ASM_System.Web
```

### Scaffold lại Database (khi SQL Server có thay đổi bảng/cột)
```powershell
cd d:\SWP\Source\ASM_System
dotnet ef dbcontext scaffold "Name=ConnectionStrings:DefaultConnection" Microsoft.EntityFrameworkCore.SqlServer --project ASM_System.Infrastructure --startup-project ASM_System.Web --context AppDbContext --context-dir DbContext --output-dir ..\ASM_System.Domain\Entities --context-namespace ASM_System.Infrastructure.DbContext --namespace ASM_System.Domain.Entities --no-onconfiguring --force
```

## 5. Authentication, hồ sơ và quản lý User

Các luồng UC-01/02/03/06/07/08/09/10/11/12/13 đã có trong `ASM_System.Web`.
Module User/Auth tuân theo cấu trúc chung của nhóm, mỗi class/interface/record ở một file riêng:

```text
ASM_System.Application/DTOs/{Accounts,Common}          Request/response DTO
ASM_System.Application/Interfaces/IRepositories        IUserRepository
ASM_System.Application/Interfaces/IServices            Hợp đồng từng service
ASM_System.Infrastructure/Implement/Repositories       UserRepository → AppDbContext
ASM_System.Infrastructure/Implement/Services           Authentication, Registration,
                                                      PasswordReset, Profile, Admin và adapter
ASM_System.Web/Controllers                           Controller MVC nhận request → Service
ASM_System.Web/Models/{Account,Profile,AdminUsers}       ViewModel và kiểm tra dữ liệu form
ASM_System.Web/Services/{Interfaces,Implement}          Xử lý cookie và URL riêng của Web
```

Controller gọi service qua interface, service gọi repository qua interface; repository là nơi dùng
`AppDbContext`. Dịch vụ gửi email, băm mật khẩu, token và lưu ảnh được tách riêng. Admin dùng vai
trò `ROLE_ADMINISTRATOR`.

```powershell
cd 'D:\KY 8\SWP\Project\ASM_System'
dotnet build ASM_System.sln
dotnet run --project ASM_System.Web --launch-profile http
```

Mở `http://localhost:5132/Account/Login`. Connection string có thể ghi đè bằng biến môi trường
`ConnectionStrings__DefaultConnection` để dùng database `AMS_Development` trên máy thay vì database online.
Không đưa mật khẩu database hoặc SMTP vào Git.

Để đăng ký/xác thực email và đặt lại mật khẩu hoạt động, cấu hình `Email:Smtp:Host`,
`Email:Smtp:Port` (mặc định 587), `Email:Smtp:From`, `Email:Smtp:Username`,
`Email:Smtp:Password` bằng environment variables (`Email__Smtp__Host`, ...)
hoặc .NET User Secrets. Nếu chưa có SMTP, đăng ký trả thông báo cấu hình thiếu.
Trang `/Account/ResendVerification` cho phép gửi lại liên kết khi lần gửi đầu thất bại.
Khi chạy Development với User Secrets, `ConnectionStrings:DefaultConnection` có thể trỏ
vào `AMS_Development` cục bộ; hãy kiểm tra database đích trước khi đăng ký thử.
`App:PublicBaseUrl` quyết định tên miền trong email xác thực và đặt lại mật khẩu. Development
mặc định dùng `http://localhost:5132`; khi triển khai phải đặt URL HTTPS công khai trong cấu hình.
Không lấy URL từ `Host` của request. Ảnh đại diện được lưu tại `wwwroot/uploads/avatars` (tối đa
2 MB, JPEG/PNG/WebP); khi triển khai cần lưu bền vững thư mục này.

Sau đăng nhập, `DashboardController` chuyển Admin đến dashboard quản trị, các vai trò khác đến
dashboard riêng. Màn hình dashboard của Lecturer, Subject Manager và Student hiện là trang nền
để các nhóm chức năng tương ứng bổ sung nội dung. Cookie đăng nhập bị thu hồi khi trạng thái,
vai trò hoặc mật khẩu của tài khoản thay đổi.

Script seed SQL Server hiện lưu `REPLACE_WITH_JAVA_PASSWORD_HASH` cho các user mẫu;
đây không phải hash hợp lệ của ứng dụng .NET. Cần tạo/reset mật khẩu bằng `PasswordService`
trên database phát triển trước khi thử đăng nhập. Không chạy seed lại trên database online.

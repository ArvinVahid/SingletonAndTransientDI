
# MiniDI — درک Dependency Injection از مفاهیم بنیادی

یک DI Container کوچک و آموزشی که با C# نوشته شده است.

هدف MiniDI این است که با پیاده‌سازی رفتار اصلی متدهای آشنای `AddSingleton`، `AddTransient` و `GetRequiredService` بفهمیم پشت صحنه‌ی سیستم تزریق وابستگی در .NET چه اتفاقی می‌افتد. این پروژه جایگزین `Microsoft.Extensions.DependencyInjection` در محیط Production نیست.

> هدف، یادگیری یک API دیگر نیست؛ هدف این است که بفهمیم چرا این API وجود دارد، چه مشکلی را حل می‌کند و چگونه رفتارش از مفاهیم معمولی C# مانند اشیا، Referenceها، Constructorها و Collectionها شکل می‌گیرد.

## فهرست مطالب

- [چرا تزریق وابستگی به وجود آمد؟](#why-di)
- [تفاوت DI و DI Container](#di-container)
- [ساختار پروژه](#structure)
- [اجزای اصلی](#building-blocks)
- [ثبت سرویس یا Registration](#registration)
- [دریافت سرویس یا Resolution](#resolution)
- [طول عمر و هویت اشیا](#lifetimes)
- [مسئله Captive Dependency](#captive)
- [اجرای آزمایش](#experiment)
- [ارتباط با ASP.NET Core و Redis](#redis)
- [محدودیت‌ها و مسیر توسعه](#roadmap)
- [منابع](#references)

<a name="why-di"></a>
## چرا تزریق وابستگی به وجود آمد؟

فرض کنید کلاس `Car` برای کار کردن به یک موتور نیاز دارد:

```csharp
public sealed class Car
{
    private readonly Engine _engine = new Engine();
}
```

این کد کاملاً معتبر است. اما اکنون `Car` دو مسئولیت دارد: استفاده از موتور و تصمیم‌گیری درباره‌ی نحوه‌ی ساخت آن. اگر ساخت موتور نیازمند تنظیمات، وابستگی‌های دیگر یا مدیریت منابع باشد، این مسئولیت‌ها وارد کلاس `Car` می‌شوند. جایگزین کردن موتور واقعی با نمونه‌ی آزمایشی نیز دشوارتر خواهد بود.

به‌جای آن، وابستگی را صریح اعلام می‌کنیم:

```csharp
public sealed class Car
{
    private readonly IEngine _engine;

    public Car(IEngine engine)
    {
        _engine = engine;
    }
}
```

اکنون Constructor مشخص می‌کند `Car` برای کار کردن به چه چیزی نیاز دارد. این Constructor یک Reference موجود را دریافت و ذخیره می‌کند؛ موتور جدیدی نمی‌سازد. انتخاب پیاده‌سازی بر عهده‌ی فراخواننده است:

```csharp
IEngine engine = new Engine();
var car = new Car(engine);
```

این همان **Constructor Injection** است، حتی بدون وجود Container. وابستگی `Car` به یک قرارداد به‌جای پیاده‌سازی مشخص، زمینه‌ی اجرای اصل Dependency Inversion را نیز فراهم می‌کند، به شرطی که قرارداد بر اساس نیاز مصرف‌کننده طراحی شده باشد.

Constructor وضعیت اولیه‌ی شیء را برقرار می‌کند و می‌تواند شرایط لازم برای معتبر بودن آن (Invariantها) را تضمین کند. تخصیص حافظه وظیفه‌ی Runtime است، نه صرفاً Constructor.

<a name="di-container"></a>
## تفاوت DI و DI Container

تزریق وابستگی یک تکنیک طراحی است. DI Container ابزاری برای خودکارسازی ساخت و اتصال اشیا و مدیریت طول عمر آن‌هاست.

ساخت دستی اشیا نیز کاملاً معتبر است:

```csharp
var engine = new Engine();
var car1 = new Car(engine);
var car2 = new Car(engine);
```

اینجا عمداً یک موتور را بین دو ماشین به اشتراک گذاشته‌ایم. در برنامه‌های بزرگ‌تر، اشیا به یکدیگر وابسته‌اند و یک Dependency Graph تشکیل می‌دهند. Container قوانین ساخت این گراف و استفاده‌ی مجدد از نمونه‌ها را متمرکز می‌کند.

| مفهوم | مسئولیت |
| --- | --- |
| Constructor | آماده‌سازی وضعیت اولیه‌ی شیء و دریافت وابستگی‌ها |
| Dependency Injection | تأمین وابستگی‌ها از بیرون کلاس مصرف‌کننده |
| Dependency Inversion | جداسازی سیاست‌های سطح بالا از پیاده‌سازی مشخص با Abstraction مناسب |
| DI Container | خودکارسازی ساخت، Resolution و سیاست‌های طول عمر |

Container دستور `new` را حذف نمی‌کند؛ مسئولیت ساخت را به یک مکانیزم مرکزی منتقل می‌کند. همچنین به‌صورت خودکار سرویس‌ها را Thread-safe یا معماری را Loosely Coupled نمی‌کند.

<a name="structure"></a>
## ساختار پروژه

```text
MiniDI/
├── Abstractions/
│   ├── ServiceLifetime.cs
│   └── ServiceDescriptor.cs
├── Container/
│   └── MiniContainer.cs
├── Services/
│   ├── IEngine.cs
│   ├── Engine.cs
│   └── Car.cs
└── Program.cs
```

این ساختار مطابق پیاده‌سازی آموزشی پروژه است و به هیچ پکیج خارجی DI نیاز ندارد.

<a name="building-blocks"></a>
## اجزای اصلی

### ServiceLifetime

```csharp
public enum ServiceLifetime
{
    Singleton,
    Transient
}
```

Lifetime یک سیاست برای تعیین نحوه‌ی استفاده‌ی مجدد از نمونه‌ها هنگام Resolution است، نه نوع خاصی از اشیا در CLR.

### ServiceDescriptor

```csharp
public sealed class ServiceDescriptor
{
    public Type ServiceType { get; }
    public Type ImplementationType { get; }
    public ServiceLifetime Lifetime { get; }

    public ServiceDescriptor(
        Type serviceType,
        Type implementationType,
        ServiceLifetime lifetime)
    {
        ServiceType = serviceType;
        ImplementationType = implementationType;
        Lifetime = lifetime;
    }
}
```

Descriptor نوعی Metadata است؛ اطلاعات سرویس را توصیف می‌کند، بدون اینکه خود سرویس را بسازد. Propertyهای آن پس از ساخت فقط خواندنی هستند.

برای `AddSingleton<IEngine, Engine>()` اطلاعات زیر ذخیره می‌شوند:

| Property | مقدار |
| --- | --- |
| ServiceType | `typeof(IEngine)` |
| ImplementationType | `typeof(Engine)` |
| Lifetime | `ServiceLifetime.Singleton` |

### MiniContainer

Container اطلاعات ثبت سرویس‌ها را از نمونه‌های ساخته‌شده جدا می‌کند:

```csharp
private readonly Dictionary<Type, ServiceDescriptor>
    _registrations = new();

private readonly Dictionary<Type, object>
    _singletonInstances = new();
```

Dictionary اول به این سؤال پاسخ می‌دهد: **چگونه باید این سرویس را فراهم کنم؟** دومی پاسخ می‌دهد: **آیا قبلاً نمونه‌ی Singleton این سرویس را ساخته‌ام؟**

<a name="registration"></a>
## ثبت سرویس یا Registration: واقعاً چه اتفاقی می‌افتد؟

```csharp
container.AddSingleton<IEngine, Engine>();
container.AddTransient<Car, Car>();
```

هر دو متد عمومی ثبت، کار مشترک خود را به متد خصوصی زیر واگذار می‌کنند:

```csharp
private void Register<TService, TImplementation>(
    ServiceLifetime lifetime)
    where TService : class
    where TImplementation : class, TService
{
    var descriptor = new ServiceDescriptor(
        typeof(TService),
        typeof(TImplementation),
        lifetime);

    _registrations.Add(descriptor.ServiceType, descriptor);
}
```

Generic Constraintها تضمین می‌کنند که پیاده‌سازی از نوع مرجع و قابل انتساب به نوع سرویس باشد. عبارت `typeof(Engine)` اطلاعات نوع را در Runtime فراهم می‌کند، نه یک نمونه از `Engine` را.

پس از ثبت، Dictionary مربوط به Descriptorها دو ورودی دارد، اما Dictionary نمونه‌های Singleton خالی است. هنوز Constructor هیچ‌کدام از سرویس‌ها اجرا نشده است.

<a name="resolution"></a>
## دریافت سرویس یا Resolution: از Type تا Object

API عمومی درخواست Generic را به یک Type در Runtime تبدیل می‌کند:

```csharp
public T GetRequiredService<T>() where T : class
{
    return (T)Resolve(typeof(T));
}
```

الگوریتم مرکزی Container:

```csharp
private object Resolve(Type serviceType)
{
    if (!_registrations.TryGetValue(serviceType, out var descriptor))
    {
        throw new InvalidOperationException(
            $"Service '{serviceType.Name}' is not registered.");
    }

    if (descriptor.Lifetime == ServiceLifetime.Singleton)
    {
        if (_singletonInstances.TryGetValue(serviceType, out var existingInstance))
        {
            return existingInstance;
        }
    }

    var instance = CreateInstance(descriptor);

    if (descriptor.Lifetime == ServiceLifetime.Singleton)
    {
        _singletonInstances[serviceType] = instance;
    }

    return instance;
}
```

منطق ساخت از **Reflection** برای بررسی Constructorهای عمومی و نوع پارامترهای آن‌ها استفاده می‌کند:

```csharp
private object CreateInstance(ServiceDescriptor descriptor)
{
    var constructor = descriptor.ImplementationType
        .GetConstructors().Single();

    var parameters = constructor.GetParameters();

    var arguments = parameters
        .Select(parameter => Resolve(parameter.ParameterType))
        .ToArray();

    return constructor.Invoke(arguments);
}
```

فراخوانی بازگشتی `Resolve` نکته‌ی اصلی این پیاده‌سازی است. هر پارامتر Constructor خودش یک درخواست برای سرویس است. وابستگی‌های آن باید پیش از اجرای Constructor تأمین شوند. Constructor بدون پارامتر به‌طور طبیعی آن شاخه از Recursion را خاتمه می‌دهد.

```mermaid
flowchart TD
    A["درخواست نوع سرویس"] --> B{"سرویس ثبت شده؟"}
    B -- خیر --> E["پرتاب Exception"]
    B -- بله --> C{"نمونه Singleton موجود است؟"}
    C -- بله --> R["بازگرداندن نمونه موجود"]
    C -- خیر --> D["بررسی Constructor"]
    D --> F["Resolve بازگشتی پارامترها"]
    F --> G["اجرای Constructor"]
    G --> H{"Singleton است؟"}
    H -- بله --> I["ذخیره نمونه"]
    I --> J["بازگرداندن نمونه"]
    H -- خیر --> J
```

### دنبال کردن اولین Resolution کلاس Car

فرض کنید `Car` از نوع Transient و `IEngine` از نوع Singleton است:

```text
Resolve(Car)
  پیدا کردن Descriptor ماشین
  بررسی Car(IEngine engine)
  Resolve(IEngine)
    پیدا کردن Descriptor مربوط به IEngine -> Engine
    نمونه قبلی موتور وجود ندارد
    اجرای Engine()
    ذخیره Engine #1
    بازگرداندن Engine #1
  اجرای Car(Engine #1)
  بازگرداندن Car #1
```

در Resolution دوم، `Car #2` ساخته می‌شود، اما Resolution بازگشتی موتور بلافاصله `Engine #1` را بازمی‌گرداند.

```mermaid
flowchart LR
    C1[Car #1] --> E[Engine #1]
    C2[Car #2] --> E
```

در این مثال سه شیء از نوع سرویس داریم: دو ماشین و یک موتور. خود Container و Metadataها تخصیص‌های حافظه‌ی جداگانه‌ای هستند.

<a name="lifetimes"></a>
## طول عمر و هویت اشیا

- **Singleton:** در اولین Resolution موفق، نمونه به‌صورت Lazy ساخته و برای درخواست‌های بعدی در همان MiniContainer نگهداری می‌شود.
- **Transient:** در هر Resolution نمونه‌ای جدید ساخته می‌شود، بدون اینکه برای استفاده‌ی مجدد در Cache نمونه‌ها ذخیره شود.

دو بار `Car` را Resolve می‌کنیم، با فرض اینکه سرویس‌ها جای دیگری درخواست نشوند:

| Lifetime ماشین | Lifetime موتور | تعداد ماشین ساخته‌شده | تعداد موتور ساخته‌شده |
| --- | --- | ---: | ---: |
| Singleton | Singleton | ۱ | ۱ |
| Singleton | Transient | ۱ | ۱ |
| Transient | Singleton | ۲ | ۱ |
| Transient | Transient | ۲ | ۲ |

سرویس Transient با هر بار اجرای متدهایش دوباره ساخته نمی‌شود؛ تنها وقتی Container مجدداً آن را Resolve کند، نمونه‌ی تازه ایجاد می‌شود.

Singleton نیز یک شیء یکتا در کل جهان نیست. نمونه‌های مستقل `MiniContainer` دارای Dictionaryهای مستقل هستند و می‌توانند Singletonهای جداگانه بسازند. به همین ترتیب، Processهای مستقل ASP.NET Core معمولاً Root Providerهای جداگانه دارند.

### Reference با Object یکسان نیست

```csharp
var engine1 = new Engine();
var engine2 = engine1;

Console.WriteLine(ReferenceEquals(engine1, engine2)); // True
```

Assignment ارجاع را کپی می‌کند، نه خود شیء را. Singleton ذخیره‌شده نیز به همین دلیل کار می‌کند: Container ارجاع به همان شیء موجود را برمی‌گرداند.

سیاست Lifetime برنامه‌ی زمان‌بندی Garbage Collection نیست. تا وقتی ارجاع‌های زنده و قابل دسترسی به شیء وجود دارند، شیء قابل دسترسی باقی می‌ماند. غیرقابل دسترسی شدن نیز به معنی آزادسازی فوری حافظه یا Dispose قطعی نیست.

<a name="captive"></a>
## مسئله Captive Dependency

اگر `Car` از نوع Singleton و موتور آن Transient باشد، چه می‌شود؟

```csharp
container.AddTransient<IEngine, Engine>();
container.AddSingleton<Car, Car>();

var car1 = container.GetRequiredService<Car>();
var car2 = container.GetRequiredService<Car>();
```

اولین درخواست یک موتور و یک ماشین می‌سازد. درخواست دوم قبل از رسیدن به Constructor ماشین یا Resolve کردن وابستگی‌هایش، نمونه‌ی موجود ماشین را برمی‌گرداند.

ماشین ارجاع موتور دریافتی را نگه می‌دارد. در عمل طول عمر آن نمونه‌ی موتور افزایش پیدا می‌کند، اما **رجیستری موتور به Singleton تبدیل نمی‌شود**. دو درخواست مستقیم بعدی برای `IEngine` همچنان دو موتور جدید می‌سازند.

نگهداری یک وابستگی Transient توسط سرویس بلندعمر الزاماً اشتباه نیست؛ اما ممکن است با فرضیات مربوط به وضعیت، هم‌زمانی یا مالکیت منابع ناسازگار باشد. در Microsoft DI، وابستگی مستقیم Singleton به Scoped یکی از مهم‌ترین موارد ناسازگاری Lifetime است.

<a name="experiment"></a>
## اجرای آزمایش

به یک .NET SDK سازگار با Target Framework پروژه نیاز داریم. در پوشه‌ی حاوی `MiniDI.csproj` اجرا کنید:

```bash
dotnet run
```

کد زیر را در `Program.cs` قرار دهید:

```csharp
using MiniDI.Container;
using MiniDI.Services;

var container = new MiniContainer();
container.AddSingleton<IEngine, Engine>();
container.AddTransient<Car, Car>();

Console.WriteLine("Services registered");

var car1 = container.GetRequiredService<Car>();
var car2 = container.GetRequiredService<Car>();

Console.WriteLine($"Same car: {ReferenceEquals(car1, car2)}");
Console.WriteLine($"Same engine ID: {car1.EngineId == car2.EngineId}");
```

خروجی مورد انتظار، با فرض وجود لاگ Constructorها و Property مبتنی بر GUID در سرویس‌های نمونه:

```text
Services registered
Engine constructed
Car constructed
Car constructed
Same car: False
Same engine ID: True
```

مقایسه‌ی GUID در این مثال یک روش آموزشی برای تشخیص هویت موتور است. اگر هر دو Reference در دسترس باشند، `ReferenceEquals` روش مستقیم بررسی هویت مرجع است.

هر بار فقط یک Lifetime را تغییر دهید و پیش از اجرا، خروجی Constructorها را پیش‌بینی کنید. سپس سرویسی را که ثبت نشده درخواست کنید و Exception را مشاهده کنید. در نهایت بخش جست‌وجو و ذخیره‌ی نمونه‌های Singleton را از `Resolve` حذف کنید و ببینید چگونه رفتار Container شبیه Transient می‌شود.

<a name="redis"></a>
## ارتباط با ASP.NET Core و Redis

این پروژه از یک سؤال عملی در API پروژه‌ی StockMarketWatchlist شکل گرفت: هنگام ثبت سرویس‌های Redis واقعاً چه اتفاقی می‌افتد؟

```csharp
builder.Services.AddSingleton<ConnectionMultiplexer>(
    _ => ConnectionMultiplexer.Connect(connectionString));
builder.Services.AddSingleton<RedisConnection>();
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
```

زنجیره‌ی وابستگی‌ها از `ICacheService` به `RedisCacheService`، سپس `RedisConnection` و در نهایت `ConnectionMultiplexer` می‌رسد. Multiplexer معمولاً بلندعمر و مشترک است، زیرا ساخت مکرر اتصال‌های شبکه پرهزینه است. یک Wrapper سبک برای Cache الزاماً به همان Lifetime نیاز ندارد.

در Microsoft DI، عبارت `builder.Services` یک `IServiceCollection` حاوی Descriptorهاست. متد `builder.Build()` برنامه و Root Service Provider آن را آماده می‌کند که از طریق `app.Services` قابل دسترسی است. متد `GetRequiredService<T>()` سرویس را درخواست می‌کند و در صورت نبود رجیستری، به‌جای `null` یک Exception ایجاد می‌کند.

MiniDI عمداً Registration و Resolution را در یک کلاس ترکیب کرده است و هنوز معماری جداگانه‌ی Collection و Provider را ندارد. در نسخه‌ی فعلی، ثبت بر اساس Type پشتیبانی می‌شود، اما Factory Registration مورد استفاده برای ساخت `ConnectionMultiplexer` هنوز پیاده‌سازی نشده است.

در کد برنامه بهتر است وابستگی‌ها را در Constructor اعلام کنیم، نه اینکه مرتباً از طریق `IServiceProvider` به دنبال سرویس‌ها بگردیم. Resolution دستی برای آزمایش و نقاط ترکیب اشیا مفید است، اما استفاده‌ی گسترده از Service Locator می‌تواند وابستگی‌ها را پنهان کند.

<a name="roadmap"></a>
## محدودیت‌ها و مسیر توسعه

این پروژه آموزشی است، نه یک Container آماده‌ی Production. طراحی فعلی فرض می‌کند Resolution به‌صورت ترتیبی انجام می‌شود، برای هر نوع سرویس یک رجیستری وجود دارد و هر پیاده‌سازی دقیقاً یک Constructor عمومی دارد.

| قابلیت | MiniDI | Microsoft DI |
| --- | --- | --- |
| ثبت بر اساس Type | پشتیبانی می‌شود | پشتیبانی می‌شود |
| Singleton و Transient | پشتیبانی می‌شود | پشتیبانی می‌شود |
| Constructor Injection بازگشتی | پشتیبانی می‌شود | پشتیبانی می‌شود |
| Scoped | برنامه‌ریزی شده | پشتیبانی می‌شود |
| ثبت Factory یا Instance | برنامه‌ریزی شده | پشتیبانی می‌شود |
| ثبت چندگانه و `IEnumerable<T>` | پیاده‌سازی نشده | پشتیبانی می‌شود |
| انتخاب Constructor و تشخیص وابستگی حلقوی | پیاده‌سازی نشده | پشتیبانی می‌شود |
| Resolution هم‌زمان و Dispose قطعی | پیاده‌سازی نشده | پشتیبانی می‌شود |
| Cache کردن برنامه‌ی Resolution | پیاده‌سازی نشده | پشتیبانی می‌شود |

بدون Synchronization، چند Resolution اولیه‌ی هم‌زمان ممکن است چند نمونه‌ی ظاهراً Singleton بسازند یا در دسترسی به Dictionary دچار Race Condition شوند. وابستگی حلقوی می‌تواند باعث Recursion نامحدود شود. سرویس‌های Disposable نیز به‌صورت خودکار Dispose نمی‌شوند. این موارد محدودیت‌های آگاهانه‌ی نسخه‌ی آموزشی هستند، نه تضمین‌های آن.

### قدم‌های بعدی

- [ ] افزودن Overloadهای تک‌نوعی `AddSingleton<T>()` و `AddTransient<T>()`.
- [ ] نوشتن Unit Test برای هویت اشیا، تعداد اجرای Constructor، رجیستری‌های ناموجود و گراف وابستگی‌ها.
- [ ] پیاده‌سازی Scope با Cache نمونه‌ی مستقل برای هر Scope.
- [ ] مدیریت مالکیت منابع و Dispose کردن سرویس‌های تحت مدیریت Container.
- [ ] تشخیص Circular Dependency و اعتبارسنجی Constructorها.
- [ ] افزودن Factory Registration و ساخت Thread-safe نمونه‌های Singleton.
- [ ] جداسازی Registration از Provider ساخته‌شده و بررسی Cache کردن برنامه‌ی Resolution.

<a name="references"></a>
## منابع

مستندات و سورس رسمی برای مطالعه‌ی عمیق‌تر:

- [Microsoft Learn — Dependency injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [Microsoft Learn — Dependency injection guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection-guidelines)
- [Microsoft Learn — ServiceDescriptor](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.dependencyinjection.servicedescriptor)
- [Microsoft Learn — GetRequiredService](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.dependencyinjection.serviceproviderserviceextensions.getrequiredservice)
- [.NET runtime source — ServiceCollectionServiceExtensions.cs](https://github.com/dotnet/runtime/blob/main/src/libraries/Microsoft.Extensions.DependencyInjection.Abstractions/src/ServiceCollectionServiceExtensions.cs)
- [.NET runtime source — CallSiteFactory.cs](https://github.com/dotnet/runtime/blob/main/src/libraries/Microsoft.Extensions.DependencyInjection/src/ServiceLookup/CallSiteFactory.cs)
- [.NET runtime source — CallSiteRuntimeResolver.cs](https://github.com/dotnet/runtime/blob/main/src/libraries/Microsoft.Extensions.DependencyInjection/src/ServiceLookup/CallSiteRuntimeResolver.cs)

Container واقعی Microsoft از مکانیزم‌های پیشرفته‌تری برای ساخت Call Siteها، Cache کردن، اعتبارسنجی و Resolution استفاده می‌کند. MiniDI مفاهیم زیربنایی را توضیح می‌دهد، نه اینکه بازتولید دقیق پیاده‌سازی داخلی Microsoft باشد.

---

**به خاطر داشته باشید:** Registration نحوه‌ی تهیه‌ی شیء را توصیف می‌کند؛ Resolution آن را فراهم می‌کند؛ Constructor Injection آن را به وابستگی‌هایش متصل می‌کند؛ و Lifetime تعیین می‌کند که آیا Container از همان نمونه دوباره استفاده خواهد کرد یا خیر.

# Миграционный гайд: Переход на DatabaseService

## Что изменилось для разработчиков

### Старый подход (❌ неправильно)
```csharp
private AppDbContext _db;
private IDbContextFactory<AppDbContext> _factory;

public MyViewModel(IDbContextFactory<AppDbContext> factory)
{
    _factory = factory;
    _db = factory.CreateDbContext();  // ❌ Контекст живёт долго
}

async Task DoSomething()
{
    var item = _db.Items.FirstOrDefault(); // ❌ Может быть кэш
    item.Name = "new";
    await _db.SaveChangesAsync();
}
```

**Проблемы:**
- Контекст живёт слишком долго
- Данные кэшируются
- Конфликты между окнами
- Не видны изменения из других потоков

### Новый подход (✅ правильно)
```csharp
private readonly DatabaseService _db;

public MyViewModel(DatabaseService databaseService)
{
    _db = databaseService;  // ✅ Injected singleton
}

async Task DoSomething()
{
    var item = await _db.Execute(async context =>
    {
        return await context.Items.FirstOrDefaultAsync();
    });

    // Если нужно обновить:
    await _db.UpdatePoint(item);  // ✅ Свежий контекст + SaveChanges
}
```

**Преимущества:**
- Каждая операция = свежий контекст
- Нет кэширования
- Безопасно для многопоточности
- Всегда актуальные данные

## Готовые методы DatabaseService

### Получение данных
```csharp
// Оборудование со всеми связями
var equipment = await _db.GetEquipmentWithDetails(equipmentId);
var allEquipment = await _db.GetAllEquipmentWithDetails();

// Отдельные сущности
var point = await _db.GetPoint(pointId);
var alarms = await _db.GetAlarms(equipmentId, take: 100);
var history = await _db.GetPointHistory(pointId, from, to);

// Изображения
var images = await _db.GetEquipmentImages(equipmentId);
```

### Создание/Обновление/Удаление
```csharp
// Создание
var newPoint = await _db.CreatePoint(point);
var newEquipment = await _db.CreateEquipment(equipment);

// Обновление
await _db.UpdatePoint(point);
await _db.UpdateEquipment(equipment);

// Удаление
await _db.DeletePoint(pointId);
await _db.DeleteEquipmentImages(equipmentId);
```

### Специальные операции
```csharp
// Квитирование тревоги
await _db.AcknowledgeAlarm(alarmId);

// Добавление изображения
await _db.AddEquipmentImage(image);

// Удаление всех изображений
await _db.DeleteEquipmentImages(equipmentId);
```

### Произвольные операции
```csharp
// С возвращаемым значением
var result = await _db.Execute(async context =>
{
    var items = await context.Items
        .Where(x => x.Active)
        .ToListAsync();
    return items.Count;
});

// Без возвращаемого значения
await _db.Execute(async context =>
{
    var items = await context.Items.ToListAsync();
    foreach (var item in items)
        item.Active = false;
    await context.SaveChangesAsync();
});
```

## Паттерны использования в UI

### После редактирования (обновляем UI)
```csharp
[RelayCommand]
private async Task EditPoint(EquipmentPoint point)
{
    var vm = new EditPointViewModel(point, _db);
    var window = new EditPointWindow { DataContext = vm };
    window.ShowDialog();

    // ✅ Перезагружаем из БД
    var updated = await _db.GetEquipmentWithDetails(Equipment.Id);
    Equipment = updated;
    await SubscribePointsAsync();
}
```

### Очистка и пересоздание коллекции
```csharp
private async Task RefreshAlarmsAsync()
{
    var alarms = await _db.GetAlarms(equipmentId, take: 100);

    Application.Current.Dispatcher.Invoke(() =>
    {
        Alarms.Clear();  // ✅ Очищаем
        foreach (var alarm in alarms)
            Alarms.Add(alarm);  // ✅ Добавляем свежие данные
    });
}
```

### Асинхронная операция с диалогом
```csharp
[RelayCommand]
private async Task AddPoint(double x, double y)
{
    // 1. Создаём в БД
    var point = await _db.CreatePoint(new EquipmentPoint { ... });

    // 2. Открываем диалог редактирования
    var vm = new EditPointViewModel(point, _db);
    var window = new EditPointWindow { DataContext = vm };
    window.ShowDialog();

    // 3. Перезагружаем из БД
    var equipment = await _db.GetEquipmentWithDetails(Equipment.Id);
    Equipment = equipment;
}
```

## Регистрация в DI

В `App.xaml.cs`:
```csharp
services.AddSingleton<DatabaseService>();  // ✅ Singleton безопасен

services.AddTransient<EquipmentDetailsViewModel>();
services.AddTransient<MainViewModel>();
```

`DatabaseService` - Singleton, потому что он только создаёт контексты, не хранит их.

## Миграция существующего кода

### Шаг 1: Замена конструктора
```csharp
// ❌ Было
public MyViewModel(IDbContextFactory<AppDbContext> factory)
{
    _factory = factory;
}

// ✅ Стало
public MyViewModel(DatabaseService databaseService)
{
    _db = databaseService;
}
```

### Шаг 2: Замена полей
```csharp
// ❌ Было
private AppDbContext _db;
private AppDbContext _alarmsContext;
private IDbContextFactory<AppDbContext> _factory;

// ✅ Стало
private readonly DatabaseService _db;
```

### Шаг 3: Замена методов
```csharp
// ❌ Было
var items = await _db.Items.ToListAsync();
_db.Items.Add(item);
await _db.SaveChangesAsync();

// ✅ Стало
var items = await _db.Execute(async context =>
    await context.Items.AsNoTracking().ToListAsync()
);

var newItem = await _db.CreatePoint(item);
```

## Тестирование

После изменений:
1. Откройте окно оборудования
2. Добавьте новую точку - ✅ должна отразиться в UI без перезагрузки
3. Отредактируйте точку - ✅ изменения видны сразу
4. Квитируйте тревогу в одном окне - ✅ должна обновиться везде
5. Откройте второе окно оборудования - ✅ данные должны быть синхронизированы

## FAQ

**Q: Почему DatabaseService - Singleton?**  
A: Потому что он не хранит контексты. Каждый вызов метода создаёт новый контекст через `_factory.CreateDbContextAsync()`.

**Q: Что если мне нужна транзакция?**  
A: Используйте метод `Execute()`:
```csharp
await _db.Execute(async context =>
{
    using var transaction = await context.Database.BeginTransactionAsync();
    try
    {
        // операции
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
});
```

**Q: Почему всегда AsNoTracking()?**  
A: Потому что каждый контекст создаётся и удаляется в рамках одного метода. Tracking был бы излишним.

**Q: Может быть n+1 проблема?**  
A: Нет, потому что мы используем `.Include()` при загрузке связей. Смотрите `GetEquipmentWithDetails()`.

**Q: Что делать с循环ссылками?**  
A: Используйте `AsNoTracking()` и избегайте циклических Include. В необходимых случаях используйте projection (`.Select()`).

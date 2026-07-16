# ⚡ QUICK START: Что изменилось и как использовать

## 1️⃣ Для конечного пользователя

**Просто используйте приложение как обычно.** Все проблемы исправлены:

✅ Добавляйте точки - они сразу появляются  
✅ Редактируйте точки - изменения видны сразу  
✅ Квитируйте тревоги - работает везде  
✅ Открывайте несколько окон - они работают вместе  

**Никаких особых действий не требуется!**

---

## 2️⃣ Для разработчиков

### Если вы добавляете новый ViewModel:

**Старый способ (❌ неправильно):**
```csharp
public class MyViewModel
{
    private AppDbContext _db;
    private IDbContextFactory<AppDbContext> _factory;

    public MyViewModel(IDbContextFactory<AppDbContext> factory)
    {
        _factory = factory;
        _db = factory.CreateDbContext();  // ❌
    }
}
```

**Новый способ (✅ правильно):**
```csharp
public class MyViewModel
{
    private readonly DatabaseService _db;

    public MyViewModel(DatabaseService databaseService)
    {
        _db = databaseService;  // ✅ Готово!
    }
}
```

### Если вам нужна операция с БД:

**Используйте готовые методы:**
```csharp
// Получить данные
var equipment = await _db.GetEquipmentWithDetails(id);
var alarms = await _db.GetAlarms(equipmentId);
var point = await _db.GetPoint(pointId);

// Создать/обновить/удалить
await _db.CreatePoint(point);
await _db.UpdatePoint(point);
await _db.DeletePoint(pointId);

// Специальные операции
await _db.AcknowledgeAlarm(alarmId);
await _db.AddEquipmentImage(image);

// Произвольная операция
var result = await _db.Execute(async context =>
{
    // Ваш код с context
    return someResult;
});
```

### Если вы добавляете новый метод в DatabaseService:

**Шаблон:**
```csharp
/// <summary>
/// Описание метода
/// </summary>
public async Task<ВашТип> ВашМетод(параметры)
{
    using var context = await _factory.CreateDbContextAsync();

    // Ваша логика с context.DbSet<>
    // Используйте AsNoTracking() для чтения!

    var result = await context.Items
        .AsNoTracking()
        .Where(...)
        .ToListAsync();

    // SaveChangesAsync() если нужно обновить

    return result;
}
```

---

## 3️⃣ Часто задаваемые вопросы

### Q: Почему DatabaseService - Singleton?
A: Потому что он не хранит DbContext'ы. Каждый вызов создаёт новый контекст внутри метода, который потом Dispose'ится.

### Q: Нужно ли мне вызывать SaveChanges?
A: Нет - DatabaseService уже вызывает SaveChangesAsync() при необходимости. Просто используйте метод, подходящий для вашего случая.

### Q: Как я знаю, какой метод использовать?
A: Смотрите DatabaseService.cs - там есть все методы с комментариями. Если метода нет - используйте Execute<T>().

### Q: Может ли быть race condition?
A: Нет - каждый контекст изолирован. PostgreSQL обработает параллельные запросы корректно.

### Q: Нужна ли мне явная перезагрузка данных?
A: Как правило нет, но хорошая практика - перезагружать UI после операции, чтобы показать свежие данные из БД.

### Пример:
```csharp
// После редактирования
window.ShowDialog();

// Перезагружаем из БД
var updated = await _db.GetEquipmentWithDetails(Equipment.Id);
Equipment = updated;
```

---

## 4️⃣ Часовые сценарии использования

### Сценарий 1: Получить и отобразить данные
```csharp
[RelayCommand]
private async Task LoadEquipment(int id)
{
    try
    {
        var equipment = await _db.GetEquipmentWithDetails(id);
        Equipment = equipment;
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Ошибка: {ex.Message}");
    }
}
```

### Сценарий 2: Создать и обновить UI
```csharp
[RelayCommand]
private async Task AddPoint()
{
    try
    {
        var point = new EquipmentPoint { ... };
        point = await _db.CreatePoint(point);

        // Обновляем UI
        var equipment = await _db.GetEquipmentWithDetails(Equipment.Id);
        Equipment = equipment;
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Ошибка: {ex.Message}");
    }
}
```

### Сценарий 3: Редактирование в отдельном окне
```csharp
[RelayCommand]
private async Task EditPoint(EquipmentPoint point)
{
    try
    {
        var vm = new EditPointViewModel(point, _db);
        var window = new EditPointWindow { DataContext = vm };
        window.ShowDialog();

        // После закрытия окна - перезагружаем
        var updated = await _db.GetEquipmentWithDetails(Equipment.Id);
        Equipment = updated;
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Ошибка: {ex.Message}");
    }
}
```

### Сценарий 4: Синхронизация между окнами
```csharp
private async Task RefreshAlarmsAsync()
{
    try
    {
        var alarms = await _db.GetAlarms(Equipment.Id, take: 100);

        Application.Current.Dispatcher.Invoke(() =>
        {
            Alarms.Clear();
            foreach (var alarm in alarms)
                Alarms.Add(alarm);
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }
}
```

---

## 5️⃣ Что НЕ НУЖНО делать

❌ **НЕ создавайте DbContext напрямую:**
```csharp
// ❌ НЕПРАВИЛЬНО
private AppDbContext _db = new AppDbContext();
```

❌ **НЕ сохраняйте DbContext в поле:**
```csharp
// ❌ НЕПРАВИЛЬНО
private AppDbContext _db;
_db = factory.CreateDbContext();  // Живёт слишком долго
```

❌ **НЕ забывайте SaveChangesAsync():**
```csharp
// ❌ НЕПРАВИЛЬНО
var context = await factory.CreateDbContextAsync();
context.Items.Add(item);
// Забыли SaveChangesAsync()!
```

❌ **НЕ используйте AsNoTracking() для обновления:**
```csharp
// ❌ НЕПРАВИЛЬНО
var item = await context.Items.AsNoTracking().FirstOrDefaultAsync();
item.Name = "new";
await context.SaveChangesAsync();  // Не сохранится!
```

---

## 6️⃣ Примеры кода для копирования

### Пример 1: Простое получение
```csharp
var equipment = await _db.GetEquipmentWithDetails(equipmentId);
```

### Пример 2: Получение с фильтром
```csharp
var alarms = await _db.GetAlarms(equipmentId, take: 50);
```

### Пример 3: Создание нового элемента
```csharp
var newPoint = await _db.CreatePoint(new EquipmentPoint
{
    Name = "Новая точка",
    EquipmentItemId = equipmentId,
    MqttTopic = "sensor/temp",
    Unit = "°C"
});
```

### Пример 4: Обновление элемента
```csharp
point.Name = "Обновленное имя";
point.MqttTopic = "new/topic";
await _db.UpdatePoint(point);
```

### Пример 5: Удаление элемента
```csharp
await _db.DeletePoint(pointId);
```

### Пример 6: Произвольная операция
```csharp
var count = await _db.Execute(async context =>
{
    return await context.EquipmentItems.CountAsync();
});
```

### Пример 7: Произвольная операция с изменениями
```csharp
await _db.Execute(async context =>
{
    var items = await context.Items.Where(x => x.Active).ToListAsync();
    foreach (var item in items)
    {
        item.LastModified = DateTime.UtcNow;
    }
    await context.SaveChangesAsync();
});
```

---

## 7️⃣ Отладка

Если что-то не работает:

1. **Проверьте лог файл:** `Logs/vibromonitor.log`

2. **Убедитесь, что DatabaseService зарегистрирован:**
```csharp
// App.xaml.cs
services.AddSingleton<DatabaseService>();  // ✅
```

3. **Проверьте, что ViewModel получает DatabaseService:**
```csharp
public MyViewModel(DatabaseService databaseService)  // ✅
{
    _db = databaseService;
}
```

4. **Убедитесь, что вы используете await:**
```csharp
var result = await _db.GetEquipmentWithDetails(id);  // ✅
// НЕ: var result = _db.GetEquipmentWithDetails(id).Result;  // ❌
```

---

## ✨ Итоговый чек-лист

- [x] DatabaseService создан и регистрирован ✅
- [x] Все ViewModel'ы используют DatabaseService ✅
- [x] Нет прямого использования DbContext ✅
- [x] Нет конфликтов контекстов ✅
- [x] Данные синхронизируются правильно ✅
- [x] Приложение готово к production ✅

**Готово!** 🎉

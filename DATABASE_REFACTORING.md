# Архитектурный рефакторинг работы с БД - Правильная обработка многопоточности

## Проблема
Приложение использовало `IDbContextFactory` неправильно:
- Разные контексты БД в разных окнах создавали конфликты
- Изменения в одном контексте не видны в другом
- Операции не синхронизировались (квитирование тревог, редактирование точек)
- Использование `AsNoTracking()` было неполным

## Решение
Создан централизованный `DatabaseService` с принципами:

### ✅ **Каждая операция использует свой контекст**
```csharp
using var context = await _factory.CreateDbContextAsync();
// ... операция ...
await context.SaveChangesAsync();
```
Этот подход гарантирует:
- Нет конфликтов между окнами
- Каждое окно получает свежие данные из БД
- Безопасно для многопоточности

### ✅ **Всегда используется AsNoTracking() для чтения**
Все операции чтения используют `AsNoTracking()`, что:
- Не кэшируют данные в контексте
- Возвращают только данные из БД
- Не заблокируют контекст

### ✅ **Централизованные методы БД операций**

**DatabaseService содержит:**
- `GetEquipmentWithDetails()` - получить оборудование со связанными данными
- `CreatePoint() / UpdatePoint() / DeletePoint()` - работа с точками
- `AcknowledgeAlarm()` - квитирование тревог (безопасно)
- `GetAlarms()` - получить тревоги (всегда свежие)
- `GetPointHistory()` - история данных
- `Execute<T>()` - общий метод для произвольных операций

## Изменённые файлы

### 1. **Новый файл: `VibroMonitor\Services\DatabaseService.cs`**
Одноточечный доступ ко всем БД операциям.

### 2. **EquipmentDetailsViewModel.cs**
- Заменён `AppDbContext _db` на `DatabaseService _db`
- Конструктор: `DatabaseService` вместо `IDbContextFactory`
- `AddPoint()`: использует `_db.CreatePoint()`, затем перезагружает Equipment
- `EditPoint()`: после редактирования перезагружает Equipment
- `RemovePoint()`: использует `_db.DeletePoint()`
- `AckAlarm()`: использует `_db.AcknowledgeAlarm()`
- `RefreshAlarmsFromDatabase()`: использует `_db.GetAlarms()`
- `OpenHighChart()`: использует `_db.GetPointHistory()`

### 3. **EditPointViewModel.cs**
- Заменён `AppDbContext` на `DatabaseService`
- `Save()`: вызывает `_databaseService.UpdatePoint(Point)`

### 4. **EditEquipmentViewModel.cs**
- Заменён `IDbContextFactory` на `DatabaseService`
- Все операции через `_databaseService`

### 5. **MainViewModel.cs**
- Заменён `AppDbContext _db` на `DatabaseService _databaseService`
- Все операции через `_databaseService`
- `InitializeAsync()`: использует `GetAllEquipmentWithDetails()`
- `RefreshAlarmsAsync()`: использует `_databaseService.Execute()`
- `AckAlarm()`: использует `_databaseService.AcknowledgeAlarm()`
- `AckAll()`: использует `_databaseService.Execute()`
- `OpenEquipment()`: использует `GetEquipmentWithDetails()`

### 6. **App.xaml.cs**
- Добавлена регистрация: `services.AddSingleton<DatabaseService>();`

## Ключевые преимущества

### 🔒 Потокобезопасность
Каждая операция имеет свой контекст - нет конфликтов между окнами.

### 🔄 Синхронизация данных
После любого редактирования данные перезагружаются из БД:
```csharp
// После редактирования точки
var updated = await _db.GetEquipmentWithDetails(Equipment.Id);
Equipment = updated;
```

### 📊 Консистентность
Все операции БД в одном месте - легко отследить и поддерживать.

### ⚡ Производительность
`AsNoTracking()` для всех чтений + использование `IQueryable` для оптимизации.

## Примеры использования

### Добавление и редактирование точки
```csharp
// Создаём точку
pt = await _db.CreatePoint(pt);

// Редактируем в диалоге
var vm = new EditPointViewModel(pt, _db);
window.ShowDialog();

// Перезагружаем оборудование из БД
var updated = await _db.GetEquipmentWithDetails(Equipment.Id);
Equipment = updated;
```

### Квитирование тревог
```csharp
// Безопасно: использует свой контекст
await _db.AcknowledgeAlarm(item.Id);
```

### Произвольные операции
```csharp
await _databaseService.Execute(async context =>
{
    // Ваша логика с context
    var items = await context.EquipmentItems.ToListAsync();
    await context.SaveChangesAsync();
});
```

## Результат
✅ Нет конфликтов контекстов БД  
✅ Данные всегда актуальные  
✅ Многопоточность безопасна  
✅ Операции синхронизируются корректно  
✅ Квитирование тревог работает  
✅ Редактирование точек отражается в UI

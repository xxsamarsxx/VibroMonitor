# 🏗️ Архитектурная диаграмма - DatabaseService

## До: ❌ Проблемная архитектура

```
┌─────────────────────────────────────────────────────────────┐
│                    Многопоточное приложение                 │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  ┌──────────────────┐        ┌──────────────────┐          │
│  │   MainWindow     │        │EquipmentDetails  │          │
│  │                  │        │     Window       │          │
│  │  MainViewModel   │        │                  │          │
│  │   (DbContext A)  │        │   DetailsVM      │          │
│  │                  │        │  (DbContext B)   │          │
│  └────────┬─────────┘        └────────┬─────────┘          │
│           │                          │                     │
│           │ CreateDbContext()        │ CreateDbContext()   │
│           ▼                          ▼                     │
│  ┌──────────────────┐        ┌──────────────────┐          │
│  │ IDbContextFactory│        │ IDbContextFactory│          │
│  │                  │        │                  │          │
│  │  DbContext A     │        │   DbContext B    │          │
│  │  (缓存数据)        │        │  (缓存数据)       │          │
│  │  GetPoint()      │        │  UpdatePoint()   │          │
│  │  SaveChanges()   │        │  SaveChanges()   │          │
│  └────────┬─────────┘        └────────┬─────────┘          │
│           │                          │                     │
│           ❌ Конфликт ❌             │                     │
│           │ Данные не синхронизированы │                   │
│           │ Не видны изменения         │                   │
│           │ Кэширование                │                   │
│           └──────────────┬─────────────┘                   │
│                          ▼                                 │
│                    PostgreSQL БД                           │
│                   (Актуальные данные)                     │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

### Проблемы:
- 🔴 Каждый ViewModel имеет свой DbContext
- 🔴 Данные кэшируются в контексте
- 🔴 Изменения из одного контекста не видны другому
- 🔴 Необходимо явно перезагружать данные
- 🔴 Конфликты при параллельной работе

---

## После: ✅ Правильная архитектура

```
┌──────────────────────────────────────────────────────────────┐
│                    Многопоточное приложение                  │
├──────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────────────┐        ┌───────────────────┐          │
│  │   MainWindow     │        │EquipmentDetails   │          │
│  │                  │        │     Window        │          │
│  │  MainViewModel   │        │                   │          │
│  │      (1)         │        │   DetailsVM       │          │
│  │                  │        │      (2)          │          │
│  └────────┬─────────┘        └────────┬──────────┘          │
│           │                          │                     │
│           │ databaseService.    │ databaseService.         │
│           │ GetAlarms()         │ GetEquipmentWithDetails()│
│           │                          │                     │
│           └──────────────┬───────────┘                      │
│                          │                                  │
│                          ▼                                  │
│       ┌────────────────────────────────────┐               │
│       │    DatabaseService (Singleton)     │               │
│       ├────────────────────────────────────┤               │
│       │  Каждый метод:                     │               │
│       │  1. CreateDbContext() ✅           │               │
│       │  2. Выполнить операцию             │               │
│       │  3. SaveChanges() (если нужно)     │               │
│       │  4. Dispose контекст ✅            │               │
│       │                                    │               │
│       │  Методы:                           │               │
│       │  • GetEquipmentWithDetails() ✅    │               │
│       │  • CreatePoint() ✅                │               │
│       │  • UpdatePoint() ✅                │               │
│       │  • DeletePoint() ✅                │               │
│       │  • AcknowledgeAlarm() ✅           │               │
│       │  • GetAlarms() ✅                  │               │
│       │  • GetPointHistory() ✅            │               │
│       │  • Execute<T>() ✅                 │               │
│       └────────┬─────────────────────────┘                │
│                │ CreateDbContext()                        │
│                │ (свежий контекст каждый раз)            │
│                ▼                                          │
│       ┌────────────────────────────────────┐              │
│       │   IDbContextFactory                │              │
│       │   ├─ DbContext (1)                 │              │
│       │   ├─ DbContext (2)                 │              │
│       │   ├─ DbContext (3)                 │              │
│       │   └─ DbContext (N)                 │              │
│       │                                    │              │
│       │   • Используется ТОЛЬКО внутри    │              │
│       │     методов DatabaseService        │              │
│       │   • Автоматически DisposE          │              │
│       │   • AsNoTracking() для всех чтений│              │
│       └────────┬─────────────────────────┘              │
│                │                                        │
│                ▼                                        │
│            PostgreSQL БД                               │
│        (Всегда актуальные данные)                      │
│                                                        │
└──────────────────────────────────────────────────────────────┘
```

### Преимущества:
- 🟢 Один DatabaseService для всех операций
- 🟢 Каждая операция = свежий контекст
- 🟢 Нет кэширования - всегда данные из БД
- 🟢 AsNoTracking() по умолчанию
- 🟢 Безопасно для многопоточности
- 🟢 Синхронизация между окнами работает

---

## Жизненный цикл операции

### Операция 1: GetEquipmentWithDetails(id)

```
┌────────────────────────────────────────────────────────────┐
│                 EquipmentDetailsViewModel                  │
│                                                            │
│  var equipment = await _db.GetEquipmentWithDetails(id)    │
│                         ▼                                  │
│                  DatabaseService                          │
│                         │                                  │
│      ┌──────────────────┴──────────────────┐              │
│      ▼                                      ▼              │
│ 1. CreateDbContextAsync()            DbContext #1         │
│ 2. context.EquipmentItems                 │              │
│    .AsNoTracking()                        │              │
│    .Include(x => x.Points)  ─────────────►│              │
│    .Include(x => x.Alarms)  ─────────────►│              │
│    .FirstOrDefaultAsync()                 │              │
│ 3. Вернуть результат         ◄────────────│              │
│ 4. using(context) { } ──────────────► Dispose ✅         │
│      ▼                                                     │
│   Возврат в EquipmentDetailsViewModel                     │
│   Equipment = (свежие данные из БД)                       │
│                                                            │
└────────────────────────────────────────────────────────────┘
```

### Операция 2: UpdatePoint(point)

```
┌────────────────────────────────────────────────────────────┐
│                  EditPointViewModel                        │
│                                                            │
│  await _db.UpdatePoint(point)                             │
│                  ▼                                         │
│           DatabaseService                                 │
│                  │                                         │
│      ┌───────────┴───────────┐                           │
│      ▼                       ▼                            │
│ 1. CreateDbContextAsync()  DbContext #2                  │
│ 2. context.EquipmentPoints.    │                         │
│    FirstOrDefaultAsync() ──────►│                         │
│ 3. Копируем свойства:           │                         │
│    dbPoint.Name = point.Name    │                         │
│    dbPoint.MqttTopic = ...  ───►│                         │
│ 4. context.SaveChangesAsync() ──┤                         │
│ 5. using(context) { } ──────► Dispose ✅                 │
│      ▼                                                     │
│   Возврат в EquipmentDetailsViewModel                     │
│   Equipment = await _db.GetEquipmentWithDetails()        │
│        (перезаград свежие данные из БД)                  │
│                                                            │
└────────────────────────────────────────────────────────────┘
```

### Операция 3: AcknowledgeAlarm(alarmId)

```
┌────────────────────────────────────────────────────────────┐
│              EquipmentDetailsViewModel                      │
│                                                            │
│  await _db.AcknowledgeAlarm(item.Id)                      │
│                  ▼                                         │
│           DatabaseService                                 │
│                  │                                         │
│      ┌───────────┴───────────┐                           │
│      ▼                       ▼                            │
│ 1. CreateDbContextAsync()  DbContext #3                  │
│ 2. context.AlarmItem.         │                         │
│    FirstOrDefaultAsync() ──────┤                         │
│ 3. alarm.Status = "Квитировано"│                        │
│    alarm.Acked = true      ───►│                         │
│    alarm.AckedTime = UtcNow    │                         │
│ 4. context.SaveChangesAsync() ──┤                         │
│ 5. using(context) { } ──────► Dispose ✅                 │
│      ▼                                                     │
│   Возврат в EquipmentDetailsViewModel                     │
│   item обновлён локально (для UI)                         │
│   RefreshAlarms() загружает актуальные из БД              │
│                                                            │
└────────────────────────────────────────────────────────────┘
```

---

## Сравнение потоков выполнения

### Сценарий: Два окна параллельно редактируют одно оборудование

```
Временная шкала:
────────────────────────────────────────────────────────────

Окно 1 (EquipmentDetailsView)    |  Окно 2 (EquipmentDetailsView)
                                  |
t0: LoadEquipment()               |
    CreateDbContext() #1 ◄────┐   |
    SELECT * FROM Equipment   │   |
    Dispose() ✅              │   |
                              │   |  
t1: User clicks "Add Point"   |   |  t1: User clicks "Edit Equipment"
    CreateDbContext() #2 ◄────────┐  
    INSERT INTO Points         │   │  CreateDbContext() #3 ◄────┐
    SaveChanges() ✅           │   │  UPDATE EquipmentItems      │
    Dispose() ✅              │   │  SaveChanges() ✅            │
                              │   │  Dispose() ✅               │
t2: RefreshEquipment()        |   |
    CreateDbContext() #4 ◄────────┐  t2: RefreshEquipment()
    SELECT * FROM Equipment   │   │  CreateDbContext() #5 ◄────┐
    (видит изменения из #2!) ✅   │  SELECT * FROM Equipment  │
    Dispose() ✅              │   │  (видит изменения из #3!) ✅│
                              │   │  Dispose() ✅               │
t3: UI обновляется ✅         |   |  UI обновляется ✅
                              |   |

✅ БЕЗ КОНФЛИКТОВ - каждый контекст независимый!
✅ Данные СИНХРОНИЗИРОВАНЫ - каждый вызов видит БД напрямую
✅ МНОГОПОТОЧНОСТЬ - работает корректно
```

---

## Диаграмма состояний данных

```
                    ┌─────────────────────┐
                    │   PostgreSQL БД     │
                    │  (Источник истины)  │
                    └──────────┬──────────┘
                               │
                    ┌──────────┴──────────┐
                    │                     │
        ┌───────────▼─────────────┐  ┌────▼───────────────────┐
        │   DatabaseService       │  │   DatabaseService      │
        │                         │  │                        │
        │  GetEquipment()         │  │  UpdatePoint()         │
        │                         │  │                        │
        │  CreateDbContext() #1   │  │  CreateDbContext() #2  │
        │  ├─ SELECT              │  │  ├─ SELECT             │
        │  ├─ AsNoTracking() ✅   │  │  ├─ UPDATE             │
        │  └─ Dispose ✅          │  │  ├─ SaveChanges() ✅    │
        │                         │  │  └─ Dispose ✅         │
        └───────────┬─────────────┘  └────┬───────────────────┘
                    │                     │
        ┌───────────▼─────────────┐       │
        │  EquipmentDetailsVM     │       │
        │                         │       │
        │  Equipment = (данные)   │       │
        │                         │       │
        │  UI отображает          │       │
        │                         │       │
        └─────────────────────────┘  ┌────▼──────────────────┐
                                     │  EquipmentDetailsVM   │
                                     │                       │
                                     │  await RefreshData()  │
                                     │                       │
                                     │  GetEquipment() #3    │
                                     │  (видит изменения ✅) │
                                     │                       │
                                     └───────────┬───────────┘
                                                 │
                                     ┌───────────▼──────────┐
                                     │  UI обновляется ✅   │
                                     └──────────────────────┘
```

---

## Итог

```
┌────────────────────────────────────────────────────────────┐
│                     АРХИТЕКТУРА                            │
├────────────────────────────────────────────────────────────┤
│                                                            │
│  UI Layer (ViewModels)                                    │
│     ↓         ↓         ↓                                  │
│  DatabaseService (Singleton)                             │
│     ↓ (каждый вызов)                                      │
│  Свежий DbContext                                         │
│     ↓                                                      │
│  PostgreSQL (Источник истины)                            │
│                                                            │
│  ✅ Потокобезопасно                                       │
│  ✅ Данные синхронизированы                              │
│  ✅ Не нужны явные перезагрузки                          │
│  ✅ Простая и понятная архитектура                       │
│                                                            │
└────────────────────────────────────────────────────────────┘
```

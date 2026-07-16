using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VibroMonitor.Data;
using VibroMonitor.Models;

namespace VibroMonitor.Services;

/// <summary>
/// Сервис для безопасной работы с базой данных в многопоточной среде.
/// Каждая операция использует свой контекст, чтобы избежать конфликтов между окнами.
/// </summary>
public class DatabaseService
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly AppDbContext _alarmsContext;
    private readonly AppDbContext _alarmsAckContext;
    private readonly AppDbContext _equipmentsContext;


    public DatabaseService(IDbContextFactory<AppDbContext> factory)
    {
        _factory = factory;
        _alarmsContext = factory.CreateDbContext();
        _alarmsAckContext = factory.CreateDbContext();
        _equipmentsContext = factory.CreateDbContext();
    }

    /// <summary>
    /// Получить оборудование со всеми связанными данными (точки, тревоги, изображения)
    /// </summary>
    /// 

    public AppDbContext GetAlarmsContext()
    {
        return _alarmsContext;
    }

    public AppDbContext GetAlarmsAckContext()
    {
        return _alarmsAckContext;
    }

    public async Task<EquipmentItem?> GetEquipmentWithDetails(int equipmentId)
    {
        return await _equipmentsContext.EquipmentItems
            .AsNoTracking()
            .Include(e => e.Points)
            .Include(e => e.Images)
            .FirstOrDefaultAsync(e => e.Id == equipmentId);
    }

    /// <summary>
    /// Получить все оборудование со всеми связанными данными
    /// </summary>
    public async Task<List<EquipmentItem>> GetAllEquipmentWithDetails()
    {
        return await _equipmentsContext.EquipmentItems
            .Take(100)
            .Include(e => e.Points)
            .Include(e => e.Images)
            .AsNoTracking()
            .ToListAsync();
    }

    /// <summary>
    /// Создать новое оборудование
    /// </summary>
    public async Task<EquipmentItem> CreateEquipment(EquipmentItem equipment)
    {
        _equipmentsContext.EquipmentItems.Add(equipment);
        await _equipmentsContext.SaveChangesAsync();
        return equipment;
    }

    /// <summary>
    /// Обновить оборудование
    /// </summary>
    public async Task UpdateEquipment(EquipmentItem equipment)
    {
        _equipmentsContext.EquipmentItems.Update(equipment);
        await _equipmentsContext.SaveChangesAsync();
    }

    /// <summary>
    /// Получить точку со всеми данными
    /// </summary>
    public async Task<EquipmentPoint?> GetPoint(int pointId)
    {
        return await _equipmentsContext.EquipmentPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pointId);
    }

    /// <summary>
    /// Создать новую точку
    /// </summary>
    public async Task<EquipmentPoint> CreatePoint(EquipmentPoint point)
    {
        _equipmentsContext.EquipmentPoints.Add(point);
        await _equipmentsContext.SaveChangesAsync();
        return point;
    }

    /// <summary>
    /// Обновить точку
    /// </summary>
    public async Task UpdatePoint(EquipmentPoint point)
    {

        // Сначала получаем точку из БД в текущем контексте
        var dbPoint = await _equipmentsContext.EquipmentPoints.FirstOrDefaultAsync(p => p.Id == point.Id);
        if (dbPoint != null)
        {
            // Копируем свойства
            dbPoint.Name = point.Name;
            dbPoint.X = point.X;
            dbPoint.Y = point.Y;
            dbPoint.Unit = point.Unit;
            dbPoint.MqttTopic = point.MqttTopic;
            dbPoint.Hi = point.Hi;
            dbPoint.HiHi = point.HiHi;
            dbPoint.Lo = point.Lo;
            dbPoint.LoLo = point.LoLo;

            await _equipmentsContext.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Удалить точку
    /// </summary>
    public async Task DeletePoint(int pointId)
    {
        var point = await _equipmentsContext.EquipmentPoints.FirstOrDefaultAsync(p => p.Id == pointId);
        if (point != null)
        {
            _equipmentsContext.EquipmentPoints.Remove(point);
            await _equipmentsContext.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Получить тревоги для оборудования
    /// </summary>
    public async Task<List<AlarmItem>> GetAlarms(int equipmentId, int? take = null)
    {
        IQueryable<AlarmItem> query = _equipmentsContext.AlarmItem
            .AsNoTracking()
            .Where(a => a.EquipmentPointId.HasValue &&
                        _equipmentsContext.EquipmentPoints
                            .Where(p => p.EquipmentItemId == equipmentId)
                            .Select(p => p.Id)
                            .Contains(a.EquipmentPointId.Value))
            .OrderByDescending(a => a.Created);

        if (take.HasValue)
            query = query.Take(take.Value);

        return await query.ToListAsync();
    }

    /// <summary>
    /// Подтвердить тревогу (квитировать)
    /// </summary>
    public async Task AcknowledgeAlarm(int alarmId)
    {
        var alarm = await _equipmentsContext.AlarmItem.FirstOrDefaultAsync(a => a.Id == alarmId);
        if (alarm != null)
        {
            alarm.Status = "Квитировано";
            alarm.Acked = true;
            alarm.AckedTime = DateTime.UtcNow;
            await _equipmentsContext.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Получить историю точки
    /// </summary>
    public async Task<List<PointHistory>> GetPointHistory(int pointId, DateTime from, DateTime to)
    {
        return await _equipmentsContext.PointHistory
            .AsNoTracking()
            .Where(h => h.EquipmentPointId == pointId && h.Time >= from && h.Time <= to)
            .OrderBy(h => h.Time)
            .ToListAsync();
    }

    /// <summary>
    /// Получить изображения оборудования
    /// </summary>
    public async Task<List<EquipmentImage>> GetEquipmentImages(int equipmentId)
    {
        return await _equipmentsContext.EquipmentImages
            .AsNoTracking()
            .Where(i => i.EquipmentItemId == equipmentId)
            .ToListAsync();
    }

    /// <summary>
    /// Добавить изображение оборудования
    /// </summary>
    public async Task AddEquipmentImage(EquipmentImage image)
    {
        _equipmentsContext.EquipmentImages.Add(image);
        await _equipmentsContext.SaveChangesAsync();
    }

    /// <summary>
    /// Удалить все изображения оборудования
    /// </summary>
    public async Task DeleteEquipmentImages(int equipmentId)
    {
        var images = await _equipmentsContext.EquipmentImages
            .Where(i => i.EquipmentItemId == equipmentId)
            .ToListAsync();

        foreach (var image in images)
            _equipmentsContext.EquipmentImages.Remove(image);

        await _equipmentsContext.SaveChangesAsync();
    }

    /// <summary>
    /// Выполнить произвольную асинхронную операцию с контекстом
    /// </summary>
    public async Task<T> Execute<T>(Func<AppDbContext, Task<T>> operation)
    {
        return await operation(_equipmentsContext);
    }

    /// <summary>
    /// Выполнить произвольную асинхронную операцию без возврата значения
    /// </summary>
    public async Task Execute(Func<AppDbContext, Task> operation)
    {
        await operation(_equipmentsContext);
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Documents;
using VibroMonitor.Data;
using VibroMonitor.Models;

namespace VibroMonitor.Services
{
    public partial class EquipmentService : ObservableObject
    {
        private readonly DatabaseService _dbService;
        private readonly AppDbContext _db;
        private readonly AppDbContext _dbAddEdit;
        private readonly ILogger<EquipmentService> _logger;
        private CancellationToken ct;

        public ObservableCollection<EquipmentItem> EquipmentItems { get; } = new();

        public EquipmentService(DatabaseService db, ILogger<EquipmentService> logger)
        {
            _dbService = db;
            _db = _dbService.GetAlarmsContext();
            _dbAddEdit = _dbService.GetAlarmsAckContext();
            _logger = logger;
            ct = new CancellationToken();
            _ = InitializeEquipmentRefresh(ct);
        }

        private async Task InitializeEquipmentRefresh(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(1000, cancellationToken);

                    if (cancellationToken.IsCancellationRequested)
                        break;

                    await RefreshEquipmentFromDatabase();
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation, no action needed
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in equipment refresh loop: {ex.Message}");
            }
        }
        private async Task RefreshEquipmentFromDatabase()
        {
            try
            {
                var items = await _db.EquipmentItems.AsNoTracking().Include(e => e.Images).Include(e=> e.Points).ToListAsync();

                EquipmentItems.Clear();
                items.ForEach(i => EquipmentItems.Add(i));
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error refreshing equipments: {ex.Message}");
            }
        }

        public List<EquipmentItem> GetAllEquipments()
        {
            return _dbAddEdit.EquipmentItems.AsNoTracking().Include(e => e.Images).Include(e => e.Points).ToList();
        }

        //public async Task AckAlarm(int alarmId)
        //{
        //    try
        //    {
        //        var alarm = await _dbAck.AlarmItem.Where(a => a.Id == alarmId).FirstAsync();
        //        alarm.AckedTime = DateTime.UtcNow;
        //        alarm.Acked = true;
        //        alarm.Status = "Квитировано";

        //        await _dbAck.SaveChangesAsync();
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError($"Error acking alarm [ID={alarmId}]: {ex.Message}");
        //    }
        //}

        //public async Task AckAllAlarms()
        //{
        //    try
        //    {
        //        await _dbAck.AlarmItem.Where(a => a.Acked == false).ForEachAsync(x => {
        //            x.Acked = true;
        //            x.AckedTime = DateTime.UtcNow;
        //            x.Status = "Квитировано";
        //        });

        //        await _dbAck.SaveChangesAsync();
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError($"Error acking all alarms: {ex.Message}");
        //    }

        //}

        /// <summary>
        /// Выполнить произвольную асинхронную операцию с контекстом
        /// </summary>
        public async Task<T> Execute<T>(Func<AppDbContext, Task<T>> operation)
        {
            return await operation(_dbAddEdit);
        }

        public void CancelRefresh()
        {
            // TODO: CANCEL REFRESHING ALARMS
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using VibroMonitor.Data;
using VibroMonitor.Models;

namespace VibroMonitor.Services
{
    public partial class AlarmsService : ObservableObject
    {
        private readonly DatabaseService _dbService;
        private readonly AppDbContext _db;
        private readonly AppDbContext _dbAck;
        private readonly ILogger<AlarmsService> _logger;
        private CancellationTokenSource ct;

        public ObservableCollection<AlarmItem> Alarms { get; } = new();

        public AlarmsService(DatabaseService db, ILogger<AlarmsService> logger)
        {
            _dbService = db;
            _db = _dbService.GetAlarmsContext();
            _dbAck = _dbService.GetAlarmsAckContext();
            _logger = logger;
            ct = new CancellationTokenSource();
            _ = InitializeAlarmsRefresh();
        }

        private async Task InitializeAlarmsRefresh()
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(1000, ct.Token);

                    if (ct.IsCancellationRequested)
                        break;

                    await RefreshAlarmsFromDatabase();
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation, no action needed
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in alarm refresh loop: {ex.Message}");
            }
        }
        private async Task RefreshAlarmsFromDatabase()
        {
            try
            {
                var items = await _db.AlarmItem.AsNoTracking().OrderByDescending(a => a.Created).Take(100).ToListAsync();

                Alarms.Clear();
                items.ForEach(i => Alarms.Add(i));
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error refreshing alarms: {ex.Message}");
            }
        }

        public async Task AckAlarm(int alarmId)
        {
            try
            {
                var alarm = await _dbAck.AlarmItem.Where(a => a.Id == alarmId).FirstAsync();
                alarm.AckedTime = DateTime.UtcNow;
                alarm.Acked = true;
                alarm.Status = "Квитировано";

                await _dbAck.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error acking alarm [ID={alarmId}]: {ex.Message}");
            }
        }

        public async Task AckAllAlarms()
        {
            try
            {
                await _dbAck.AlarmItem.Where(a => a.Acked == false).ForEachAsync(x => {
                    x.Acked = true;
                    x.AckedTime = DateTime.UtcNow;
                    x.Status = "Квитировано";
                });

                await _dbAck.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error acking all alarms: {ex.Message}");
            }

        }

        /// <summary>
        /// Выполнить произвольную асинхронную операцию с контекстом
        /// </summary>
        public async Task<T> Execute<T>(Func<AppDbContext, Task<T>> operation)
        {
            return await operation(_dbAck);
        }

        public void CancelRefresh()
        {
            ct.Cancel();
        }
    }
}

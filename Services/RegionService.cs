using LandData.Data;
using LandData.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Globalization;

namespace LandData.Services
{
        public class RegionService
        {
            private const string CreateHistoryTableSql = @"
            CREATE TABLE IF NOT EXISTS ChangeLogs (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                RuleId INTEGER NOT NULL,
                RegionCode TEXT NOT NULL,
                RegionName TEXT NOT NULL,
                CategoryName TEXT NOT NULL,
                FieldName TEXT NOT NULL,
                OldValue TEXT NULL,
                NewValue TEXT NULL,
                ChangedAt TEXT NOT NULL
            );";

            private static void EnsureHistoryTable(AppDbContext db)
            {
                db.Database.ExecuteSqlRaw(CreateHistoryTableSql);
            }

            public List<Region> GetAll()
            {
                using var db = new AppDbContext();

                return db.Regions
                    .Include(r => r.Rules)
                        .ThenInclude(rule => rule.Links)
                    .OrderBy(r => r.Code)
                    .ToList();
            }

            public void UpdateRule(//ВСЕ поля правила
                int ruleId,
                string? valueText,
                decimal? valueNumber,
                DateTime? editionDate,
                string? comment,
                string? note)
            {
                using var db = new AppDbContext();

                EnsureHistoryTable(db);

                using var transaction = db.Database.BeginTransaction();

                try
                {
                    var rule = db.RegionRules
                        .Include(r => r.Region)
                        .FirstOrDefault(r => r.Id == ruleId)
                        ?? throw new InvalidOperationException(
                            "Правило не найдено в базе.");

                    var now = DateTime.Now;
                    var changes = new List<ChangeLog>();

                    void AddChange(//записывает изменения, только если что-то реально поменялось
                        string field,
                        string? oldValue,
                        string? newValue)
                    {
                        if (oldValue == newValue)
                            return;

                        changes.Add(new ChangeLog
                        {
                            RuleId = rule.Id,
                            RegionCode = rule.Region.Code,
                            RegionName = rule.Region.Name,
                            CategoryName = rule.CategoryName,
                            FieldName = field,
                            OldValue = oldValue,
                            NewValue = newValue,
                            ChangedAt = now
                        });
                    }
                    //сравнение полей
                    AddChange("Значение", rule.ValueText, valueText);

                    AddChange(
                        "Числовое значение",
                        rule.ValueNumber?.ToString(
                            CultureInfo.InvariantCulture),
                        valueNumber?.ToString(
                            CultureInfo.InvariantCulture));

                    AddChange(
                        "Дата редакции",
                        rule.EditionDate?.ToString("dd.MM.yyyy"),
                        editionDate?.ToString("dd.MM.yyyy"));

                    AddChange("Комментарий", rule.Comment, comment);
                    AddChange("Примечание", rule.Note, note);

                    //Применение изменений

                    if (changes.Count > 0)
                    {
                        rule.ValueText = valueText;
                        rule.ValueNumber = valueNumber;
                        rule.EditionDate = editionDate;
                        rule.Comment = comment;
                        rule.Note = note;
                        rule.UpdatedAt = now;

                        db.ChangeLogs.AddRange(changes);

                        db.SaveChanges();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            public List<ChangeLog> GetHistory()
            {
                using var db = new AppDbContext();

                EnsureHistoryTable(db);

                return db.ChangeLogs
                    .AsNoTracking()
                    .OrderByDescending(x => x.ChangedAt)
                    .ToList();
            }
        }
    }


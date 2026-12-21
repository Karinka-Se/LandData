using LandData.Data;
using LandData.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LandData.Services
{
    public class RegionService
    {

        // Инициализация схемы
        public static void InitializeDatabase()
        {
            using var db = new AppDbContext();
            db.Database.Migrate(); // применяет миграции EF Core
        }


        public List<Region> GetAll()
        {
            using var db = new AppDbContext();

            return db.Regions
                .AsNoTracking()
                .Include(r => r.Rules)
                    .ThenInclude(rule => rule.Links)
                .OrderBy(r => r.Code)
                .ToList();
        }

        // Обновление правила с журналированием
        public void UpdateRule(
            int ruleId,
            string? valueText,
            decimal? valueNumber,
            DateTime? editionDate,
            string? comment,
            string? note)
        {
            using var db = new AppDbContext();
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

                void AddChange(string field, string? oldValue, string? newValue)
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

                AddChange("Значение", rule.ValueText, valueText);

                AddChange(
                    "Числовое значение",
                    rule.ValueNumber?.ToString(CultureInfo.InvariantCulture),
                    valueNumber?.ToString(CultureInfo.InvariantCulture));

                AddChange(
                    "Дата редакции",
                    rule.EditionDate?.ToString("dd.MM.yyyy"),
                    editionDate?.ToString("dd.MM.yyyy"));

                AddChange("Комментарий", rule.Comment, comment);
                AddChange("Примечание", rule.Note, note);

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

        // История с фильтрацией
        public List<ChangeLog> GetHistory(
            int? ruleId = null,
            string? regionCode = null,
            int skip = 0,
            int take = 100)
        {
            if (skip < 0)
                throw new ArgumentOutOfRangeException(nameof(skip));
            if (take <= 0)
                throw new ArgumentOutOfRangeException(nameof(take));

            using var db = new AppDbContext();

            var query = db.ChangeLogs.AsNoTracking();

            if (ruleId.HasValue)
                query = query.Where(x => x.RuleId == ruleId.Value);

            if (!string.IsNullOrWhiteSpace(regionCode))
                query = query.Where(x => x.RegionCode == regionCode);

            return query
                .OrderByDescending(x => x.ChangedAt)
                .ThenByDescending(x => x.Id) // стабильная сортировка при равных датах
                .Skip(skip)
                .Take(take)
                .ToList();
        }

        // Общее количество записей журнала 
        public int GetHistoryCount(int? ruleId = null, string? regionCode = null)
        {
            using var db = new AppDbContext();

            var query = db.ChangeLogs.AsNoTracking();

            if (ruleId.HasValue)
                query = query.Where(x => x.RuleId == ruleId.Value);

            if (!string.IsNullOrWhiteSpace(regionCode))
                query = query.Where(x => x.RegionCode == regionCode);

            return query.Count();
        }
    }
}
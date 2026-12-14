using System.Data;
using NSGAIINonForms.Algorithm;
using OrarNsga2;

namespace NSGAIINonForms.UI
{
    public enum ScheduleFilterType
    {
        Semigrupa,
        Profesor,
        Sala
    }

    public sealed class WeeklyGridResult
    {
        public DataTable Table { get; init; } = new();

        public HashSet<(int Row, int Col)> ConflictCells { get; init; } = new();
    }

    public sealed class EntityOption
    {
        public string Id { get; init; } = string.Empty;

        public string DisplayName { get; init; } = string.Empty;

        public override string ToString() => DisplayName;
    }

    public static class TimetableBuilder
    {
        public static List<EntityOption> GetFilterOptions(DateOrar date, ScheduleFilterType filterType)
        {
            return filterType switch
            {
                ScheduleFilterType.Semigrupa => date.GetSemigroups()
                    .Distinct()
                    .OrderBy(s => s)
                    .Select(s => new EntityOption { Id = s, DisplayName = s })
                    .ToList(),

                ScheduleFilterType.Profesor => date.Profesori
                    .OrderBy(p => p.Nume)
                    .Select(p => new EntityOption
                    {
                        Id = p.Id,
                        DisplayName = string.IsNullOrWhiteSpace(p.Nume) ? p.Id : $"{p.Nume} ({p.Id})"
                    })
                    .ToList(),

                ScheduleFilterType.Sala => date.Sali
                    .OrderBy(s => s.Id)
                    .Select(s => new EntityOption
                    {
                        Id = s.Id,
                        DisplayName = $"{s.Id} [{s.Tip}, cap. {s.Capacitate}]"
                    })
                    .ToList(),

                _ => new List<EntityOption>()
            };
        }

        public static WeeklyGridResult BuildWeeklyGrid(
            DateOrar date,
            Chromosome chromosome,
            ScheduleFilterType filterType,
            string entityId)
        {
            DataTable table = new();
            table.Columns.Add("Interval", typeof(string));
            foreach (string zi in date.Zile)
            {
                table.Columns.Add(zi, typeof(string));
            }

            Dictionary<string, string> profNames = date.Profesori
                .ToDictionary(p => p.Id, p => string.IsNullOrWhiteSpace(p.Nume) ? p.Id : p.Nume);
            Dictionary<string, string> subjectNames = date.Materii
                .ToDictionary(m => m.Id, m => string.IsNullOrWhiteSpace(m.Nume) ? m.Id : m.Nume);

            // Gruparea elementelor in functie de (intervalIndex, dayIndex)
            var buckets = new Dictionary<(int Row, int Col), List<(string Text, string Frecventa)>>();

            for (int i = 0; i < chromosome.Genes.Count; ++i)
            {
                Activitate act = date.Activitati[i];
                Gene gene = chromosome.Genes[i];

                bool matches = filterType switch
                {
                    ScheduleFilterType.Semigrupa => act.Participanti.Contains(entityId),
                    ScheduleFilterType.Profesor => act.Profesor == entityId,
                    ScheduleFilterType.Sala => gene.Sala.Id == entityId,
                    _ => false
                };

                if (!matches)
                    continue;

                int rowIdx = date.IntervaleOrare.IndexOf(gene.Slot.IntervalOrar);
                int colIdx = date.Zile.IndexOf(gene.Slot.Zi);
                if (rowIdx < 0 || colIdx < 0)
                    continue;

                string subject = subjectNames.GetValueOrDefault(act.Materie, act.Materie);
                string prof = profNames.GetValueOrDefault(act.Profesor, act.Profesor);
                string freqTag = "saptamanal" == gene.Frecventa ? string.Empty : $" [{gene.Frecventa}]";

                string participants = act.Participanti.Count > 2
                    ? $"Seria {act.AnStudiu}{act.Serie}"
                    : string.Join(", ", act.Participanti);

                string detailLine = filterType switch
                {
                    ScheduleFilterType.Semigrupa => $"Sala {gene.Sala.Id} | {prof}",
                    ScheduleFilterType.Profesor => $"Sala {gene.Sala.Id} | {participants}",
                    ScheduleFilterType.Sala => $"{participants} | {prof}",
                    _ => string.Empty
                };

                string entryText = $"{subject} ({act.Tip}){freqTag}\n{detailLine}";

                var key = (rowIdx, colIdx + 1); // +1 deoarece col 0 e "Interval"
                if (!buckets.TryGetValue(key, out List<(string Text, string Frecventa)>? list))
                {
                    list = new();
                    buckets[key] = list;
                }

                list.Add((entryText, gene.Frecventa));
            }

            HashSet<(int Row, int Col)> conflictCells = new();

            for (int r = 0; r < date.IntervaleOrare.Count; ++r)
            {
                DataRow row = table.NewRow();
                row[0] = date.IntervaleOrare[r];

                for (int c = 0; c < date.Zile.Count; ++c)
                {
                    var key = (r, c + 1);
                    if (buckets.TryGetValue(key, out List<(string Text, string Frecventa)>? entries))
                    {
                        row[c + 1] = string.Join("\n---\n", entries.Select(e => e.Text));

                        if (HasTimeConflict(entries.Select(e => e.Frecventa)))
                        {
                            conflictCells.Add(key);
                        }
                    }
                    else
                    {
                        row[c + 1] = string.Empty;
                    }
                }

                table.Rows.Add(row);
            }

            return new WeeklyGridResult
            {
                Table = table,
                ConflictCells = conflictCells
            };
        }

        public static DataTable BuildAllActivitiesTable(DateOrar date, Chromosome chromosome, int? yearFilter)
        {
            DataTable table = new();
            table.Columns.Add("An", typeof(int));
            table.Columns.Add("Zi", typeof(string));
            table.Columns.Add("Interval", typeof(string));
            table.Columns.Add("Frecventa", typeof(string));
            table.Columns.Add("Materie", typeof(string));
            table.Columns.Add("Tip", typeof(string));
            table.Columns.Add("Profesor", typeof(string));
            table.Columns.Add("Participanti", typeof(string));
            table.Columns.Add("Sala", typeof(string));

            Dictionary<string, string> profNames = date.Profesori
                .ToDictionary(p => p.Id, p => string.IsNullOrWhiteSpace(p.Nume) ? p.Id : p.Nume);
            Dictionary<string, string> subjectNames = date.Materii
                .ToDictionary(m => m.Id, m => string.IsNullOrWhiteSpace(m.Nume) ? m.Id : m.Nume);

            IEnumerable<int> orderedIndices = Enumerable.Range(0, chromosome.Genes.Count)
                .Where(i => null == yearFilter || date.Activitati[i].AnStudiu == yearFilter.Value)
                .OrderBy(i => date.Activitati[i].AnStudiu)
                .ThenBy(i => date.Zile.IndexOf(chromosome.Genes[i].Slot.Zi))
                .ThenBy(i => date.IntervaleOrare.IndexOf(chromosome.Genes[i].Slot.IntervalOrar));

            foreach (int i in orderedIndices)
            {
                Activitate act = date.Activitati[i];
                Gene gene = chromosome.Genes[i];

                string participants = act.Participanti.Count > 2
                    ? $"Seria {act.AnStudiu}{act.Serie}"
                    : string.Join(", ", act.Participanti);

                table.Rows.Add(
                    act.AnStudiu,
                    gene.Slot.Zi,
                    gene.Slot.IntervalOrar,
                    gene.Frecventa,
                    subjectNames.GetValueOrDefault(act.Materie, act.Materie),
                    act.Tip,
                    profNames.GetValueOrDefault(act.Profesor, act.Profesor),
                    participants,
                    gene.Sala.Id);
            }

            return table;
        }

        private static bool HasTimeConflict(IEnumerable<string> frequencies)
        {
            int parCount = 0;
            int imparCount = 0;

            foreach (string f in frequencies)
            {
                if ("saptamanal" == f)
                {
                    ++parCount;
                    ++imparCount;
                }
                else if ("par" == f)
                {
                    ++parCount;
                }
                else if ("impar" == f)
                {
                    ++imparCount;
                }
            }

            return parCount > 1 || imparCount > 1;
        }
    }
}
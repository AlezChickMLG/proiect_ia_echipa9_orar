using System.Text.Json;

namespace OrarNsga2
{
    public class DateOrar
    {
        public List<string> Zile { get; set; } = new();

        public List<string> IntervaleOrare { get; set; } = new();

        public List<int> AniStudiu { get; set; } = new();

        public List<string> Serii { get; set; } = new();

        public List<Grupa> Grupe { get; set; } = new();

        public List<Sala> Sali { get; set; } = new();

        public List<Profesor> Profesori { get; set; } = new();

        public List<Materie> Materii { get; set; } = new();

        public List<Activitate> Activitati { get; set; } = new();

        public static DateOrar IncarcaDinFisier(string caleFisier)
        {
            string json = File.ReadAllText(caleFisier);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<DateOrar>(json, options)
                   ?? throw new InvalidOperationException("Fișierul JSON nu a putut fi deserializat.");
        }
    }
}
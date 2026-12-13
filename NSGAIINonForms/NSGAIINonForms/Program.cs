using NSGAIINonForms.Algorithm;
using OrarNsga2;

namespace Main
{
    public class Program()
    {

        public static void Main()
        {
            string path = "Input/date_orar.json";
            DateOrar dateOrar = DateOrar.IncarcaDinFisier(path);

            double crossoverProbability = 0.9;
            
            // exista statistic o singura gena cu mutatie per cromozom
            double mutationProbability = 1.0 / dateOrar.ProblemSize();
            int populationSize = 100;

            EvolutionaryAlgorithm evolutionaryAlgorithm = new EvolutionaryAlgorithm(dateOrar, populationSize, dateOrar.ProblemSize(), crossoverProbability, mutationProbability);

            int noOfGenerations = 300;
            Population solution = evolutionaryAlgorithm.Compute(noOfGenerations);

            Population pareto = solution.FastNonDominatedSort().First();
            for (int index = 0; index < 10; index++)
            {
                pareto.Chromosomes[index].Print(dateOrar);
                Console.WriteLine();
            }
        }
    }
}
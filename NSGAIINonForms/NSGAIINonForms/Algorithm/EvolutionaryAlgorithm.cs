using System;
using System.Collections.Generic;
using System.Text;
using OrarNsga2;

namespace NSGAIINonForms.Algorithm
{
    public class EvolutionaryAlgorithm
    {
        private Random _rand { get; set; } = new();

        public DateOrar DateOrar { get; set; }

        private Operations Operations { get; set; }

        public Population Population { get; set; }

        public int PopulationSize { get; set; }

        public int ProblemSize { get; set; }

        public double CrossoverProbability { get; set; }

        public double MutationProbability { get; set; }

        // toti parametrii cu DateOrar preinstantiat
        public EvolutionaryAlgorithm(DateOrar dateOrar, int populationSize, int problemSize, double crossoverProbability, double mutationProbability)
        {
            this.DateOrar = dateOrar;
            this.Population = new Population(dateOrar, populationSize, problemSize);
            this.Operations = new Operations(crossoverProbability, mutationProbability, populationSize, problemSize);

            DateOrar = dateOrar;
            PopulationSize = populationSize;
            ProblemSize = problemSize;
            CrossoverProbability = crossoverProbability;
            MutationProbability = mutationProbability;
        }

        // toti parametrii cu path 
        public EvolutionaryAlgorithm(string path, int populationSize, int problemSize, double crossoverProbability, double mutationProbability)
        {
            this.DateOrar = DateOrar.IncarcaDinFisier(path);
            this.Population = new Population(DateOrar, populationSize, problemSize);
            this.Operations = new Operations(crossoverProbability, mutationProbability, populationSize, problemSize);

            PopulationSize = populationSize;
            ProblemSize = problemSize;
            CrossoverProbability = crossoverProbability;
            MutationProbability = mutationProbability;
        }

        // constructor cu path, unde numarul de gene este maxim
        public EvolutionaryAlgorithm(string path, int populationSize, double crossoverProbability, double mutationProbability)
        {
            this.DateOrar = DateOrar.IncarcaDinFisier(path);
            this.Population = new Population(DateOrar, populationSize);
            this.Operations = new Operations(crossoverProbability, mutationProbability, populationSize, DateOrar.ProblemSize());

            PopulationSize = populationSize;
            ProblemSize = DateOrar.ProblemSize();
            CrossoverProbability = crossoverProbability;
            MutationProbability = mutationProbability;
        }

        // Algoritmul in sine, cu numarul de generatii
        public Population Compute(int noOfGenerations, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
        {
            // Evaluare fitness-ului si a conflictelor
            Population.Evaluate();

            // Calcularea rangurilor cromozomilor
            Population.FastNonDominatedSort();

            // Selectarea parintilor prin turnir de ranguri
            Population selected = Population.SelectParentsByRank(PopulationSize);

            // Aplicarea operatiilor de incrucisare si mutatie peste parinti
            Population children = Operations.CrossoverAndMutation(DateOrar, selected);

            for (int generation = 0; generation < noOfGenerations; generation++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Calcularea noilor functii de adaptare pentru copii
                children.Evaluate();

                // Unirea copiilor cu populatia initiala evaluata
                Population union = Population.Merge(children);

                // Obtinerea fronturilor
                List<Population> fronts = union.FastNonDominatedSort();

                // Initializarea populatiei de parinti
                Population parents = new Population(DateOrar, 0, ProblemSize);

                int lastFrontIndex = -1;

                // Iterarea fiecarui front
                for (int frontIndex = 0; frontIndex < fronts.Count(); frontIndex++)
                {
                    Population front = fronts[frontIndex];

                    // Calcularea distantelor de aglomerare
                    Operations.CrowdingDistanceAssignment(front);

                    if (parents.Size() + front.Size() > PopulationSize)
                    {
                        lastFrontIndex = frontIndex;
                        break;
                    }

                    else
                    {
                        // reuniune cu front
                        parents.SelfMerge(front);
                    }
                }

                if (parents.Size() < PopulationSize && lastFrontIndex >= 0)
                {
                    // Initializarea ultimului front
                    Population lastFront = fronts[lastFrontIndex];

                    // sortare dupa rank si distanta de aglomerare
                    lastFront.SortByRankAndDistance();

                    // adaugarea in parinti a cromozomilor ramasi
                    int missing = PopulationSize - parents.Size();
                    parents.Chromosomes.AddRange(lastFront.Chromosomes.Take(missing));
                }

                selected = parents.SelectParentsByRankAndDistance(PopulationSize);
                Population = parents;
                children = Operations.CrossoverAndMutation(DateOrar, selected);

                progress?.Report(generation + 1);
            }

            return Population;
        }
    }
}

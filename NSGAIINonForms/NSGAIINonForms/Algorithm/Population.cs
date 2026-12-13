using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace NSGAIINonForms.Algorithm
{
    public class Population
    {
        public int PopulationSize { get; set; }

        public int ProblemSize { get; set; }

        public List<Chromosome> Chromosomes { get; set; }

        // datele sunt incarcate o singura data (in Program) si primite aici
        public DateOrar DateOrar { get; set; }

        private Random _rand { get; set; } = new();

        // populatie initiala: populationSize cromozomi aleatori cu toate genele
        public Population(DateOrar dateOrar, int populationSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            ProblemSize = DateOrar.ProblemSize();
            Chromosomes = new();

            for (int chromosomeIndex = 0; chromosomeIndex < populationSize; chromosomeIndex++)
            {
                Chromosomes.Add(new Chromosome(DateOrar));
            }
        }
        
        // constructor care genereaza cromozomi cu gene random, cu o populatie si numar de gene stabilite
        public Population(DateOrar dateOrar, int populationSize, int problemSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            ProblemSize = problemSize;
            Chromosomes = new();

            for (int chromosomeIndex = 0; chromosomeIndex < populationSize; chromosomeIndex++)
            {
                Chromosomes.Add(new Chromosome(DateOrar, problemSize));
            }
        }

        // populatie din cromozomi existenti (ex. copiii sau parintii selectati)
        public Population(DateOrar dateOrar, List<Chromosome> chromosomes, int populationSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            ProblemSize = chromosomes.First().NoOfGenes;
            Chromosomes = new();
                
            for (int i = 0; i < populationSize; i++)
            {
                Chromosomes.Add(chromosomes[i]);
            }
        }

        public Population(Population population)
        {
            DateOrar = population.DateOrar;
            PopulationSize = population.PopulationSize;
            ProblemSize = population.ProblemSize;
            Chromosomes = new();
            
            for (int i = 0; i < population.Size(); i++)
            {
                Chromosomes.Add(new Chromosome(population.Chromosomes[i]));
            }
        }

        public void Evaluate()
        {
            foreach (Chromosome chromosome in Chromosomes)
            {
                chromosome.Evaluate(DateOrar);
            }
        }

        public Population SelectParentsByRankAndDistance(int populationSize)
        {
            Population parents = new Population(DateOrar, 0, ProblemSize);

            for (int index = 0; index < populationSize; index++)
            {
                Chromosome firstChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                Chromosome secondChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                Chromosome chromosomeToAdd;

                while (secondChromosome == firstChromosome)
                {
                    secondChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                }

                if (firstChromosome.Rank != secondChromosome.Rank)
                    chromosomeToAdd = firstChromosome.Rank < secondChromosome.Rank ? firstChromosome : secondChromosome;

                else if (firstChromosome.CrowdingDistance != secondChromosome.CrowdingDistance)
                    chromosomeToAdd = firstChromosome.CrowdingDistance > secondChromosome.CrowdingDistance ? firstChromosome : secondChromosome;

                else
                    chromosomeToAdd = firstChromosome;

                parents.Chromosomes.Add(chromosomeToAdd);
            }

            return parents;
        }

        public Population SelectParentsByRank(int populationSize)
        {
            Population parents = new Population(DateOrar, 0, ProblemSize);

            for (int index = 0; index < populationSize; index++)
            {
                Chromosome firstChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                Chromosome secondChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                Chromosome chromosomeToAdd;

                while (secondChromosome == firstChromosome)
                {
                    secondChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                }

                if (firstChromosome.Rank != secondChromosome.Rank)
                    chromosomeToAdd = firstChromosome.Rank < secondChromosome.Rank ? firstChromosome : secondChromosome;

                else
                    chromosomeToAdd = firstChromosome;

                parents.Chromosomes.Add(chromosomeToAdd);
            }

            return parents;
        }

        public List<Population> FastNonDominatedSort()
        {
            List<Population> fronts = new();
            Population firstFront = new Population(DateOrar, 0, ProblemSize);

            // The number of chromosomes each chromosome dominates
            List<List<int>> inferiorChromosomesOfChromosome = new();

            // The number of chromosomes who dominate the specific chromosome
            List<int> superiorChromosomesOfChromosome = Enumerable.Repeat(0, Chromosomes.Count()).ToList();
            
            // Initial calculation
            for (int chromosomeIndex = 0; chromosomeIndex < Chromosomes.Count(); chromosomeIndex++)
            {
                List<int> inferiorChromosomes = new();

                Chromosome chromosome = Chromosomes[chromosomeIndex];
                for (int subChromosomeIndex = 0; subChromosomeIndex < Chromosomes.Count(); subChromosomeIndex++)
                {
                    Chromosome subChromosome = Chromosomes[subChromosomeIndex];

                    // If the chromosome dominates another chromosome
                    if (chromosome.Dominates(subChromosome))
                    {
                        inferiorChromosomes.Add(subChromosomeIndex);
                    }

                    // If the subchromosome dominates the chromosome
                    else if (subChromosome.Dominates(chromosome))
                    {
                        superiorChromosomesOfChromosome[chromosomeIndex]++;
                    }
                }

                // Updating the inferior chromosomes list
                inferiorChromosomesOfChromosome.Add(inferiorChromosomes);

                // If no chromosome dominates the chromosome
                if (superiorChromosomesOfChromosome[chromosomeIndex] == 0)
                {
                    chromosome.Rank = 1;
                    firstFront.Chromosomes.Add(chromosome);
                }
            }

            fronts.Add(firstFront);

            int rankIndex = 1;
            bool isFrontPopulated = true;

            while (isFrontPopulated)
            {
                Population currentFront = new Population(DateOrar, 0, ProblemSize);
                Population previousFront = fronts[rankIndex - 1];

                foreach (Chromosome chromosome in previousFront.Chromosomes)
                {
                    int chromosomeIndex = Chromosomes.IndexOf(chromosome);
                    List<int> inferiorChromosomes = inferiorChromosomesOfChromosome[chromosomeIndex];
                    foreach (int inferiorChromosomeIndex in inferiorChromosomes)
                    {
                        superiorChromosomesOfChromosome[inferiorChromosomeIndex]--;
                        
                        // Check to see if the chromosome has no superior chromosomes not assigned to a front
                        if (superiorChromosomesOfChromosome[inferiorChromosomeIndex] == 0)
                        {
                            // Add its rank
                            Chromosomes[inferiorChromosomeIndex].Rank = rankIndex + 1;

                            // Added it to the new front
                            currentFront.Chromosomes.Add(Chromosomes[inferiorChromosomeIndex]);
                        }
                    }
                }

                rankIndex++;
                if (currentFront.Size() > 0)
                {
                    fronts.Add(currentFront);
                }

                else
                {
                    isFrontPopulated = false;
                }
            }

            return fronts;
        }

        public bool hasChromosome(Chromosome otherChromosome)
        {
            var otherGenes = otherChromosome.Genes;

            return Chromosomes
                .Any(chromosome =>
                    Enumerable.Range(0, otherChromosome.Genes.Count())
                        .All(index =>
                        {
                            var myGenes = chromosome.Genes;
                            return myGenes[index].Slot.Zi == otherGenes[index].Slot.Zi &&
                                myGenes[index].Slot.IntervalOrar == otherGenes[index].Slot.IntervalOrar &&
                                myGenes[index].Sala.Id == otherGenes[index].Sala.Id &&
                                myGenes[index].Frecventa == otherGenes[index].Frecventa;
                        }
                        )
                );
        }

        public Population Merge(Population otherPopulation)
        {
            Population mergedPopulation = new Population(this);
            foreach (Chromosome chromosome in otherPopulation.Chromosomes)
            {
                if (!mergedPopulation.hasChromosome(chromosome))
                {
                    mergedPopulation.Chromosomes.Add(chromosome);
                    mergedPopulation.PopulationSize++;
                }
            }

            return mergedPopulation;
        }

        public void SelfMerge(Population otherPopulation)
        {
            foreach (Chromosome chromosome in otherPopulation.Chromosomes)
            {
                if (!hasChromosome(chromosome))
                {
                    Chromosomes.Add(chromosome);
                    PopulationSize++;
                }
            }
        }

        public void SortByRankAndDistance()
        {
            Chromosomes = Chromosomes
                .OrderBy(chromosome =>
                    chromosome.Rank
                ).ThenByDescending(chromosome =>
                    chromosome.CrowdingDistance
                ).ToList();
        }

        public int Size()
        {
            return Chromosomes.Count();
        }

        // Afiseaza frontul Pareto (primul front) al populatiei
        public void PrintParetoFront()
        {
            Population paretoFront = FastNonDominatedSort()[0];

            Console.WriteLine($"Frontul Pareto: {paretoFront.Size()} solutii (din {Size()})");
            PrintFrontTable(paretoFront);
        }

        // Afiseaza toate solutiile, grupate pe fronturi
        public void PrintFronts()
        {
            List<Population> fronts = FastNonDominatedSort();

            Console.WriteLine($"Populatie: {Size()} solutii, {fronts.Count} fronturi");
            for (int frontIndex = 0; frontIndex < fronts.Count; frontIndex++)
            {
                Console.WriteLine();
                Console.WriteLine($"=== Frontul {frontIndex + 1} ({fronts[frontIndex].Size()} solutii) ===");
                PrintFrontTable(fronts[frontIndex]);
            }
        }

        // Tabel cu solutiile unui front, ordonate dupa ferestrele studentilor
        private static void PrintFrontTable(Population front)
        {
            Console.WriteLine($"{"#",4} | {"Fer. studenti",13} | {"Fer. profesori",14} | {"Conflicte",9}");
            Console.WriteLine(new string('-', 49));

            List<Chromosome> sorted = front.Chromosomes
                .OrderBy(chromosome => chromosome.Fitness.StudentObjective)
                .ThenBy(chromosome => chromosome.Fitness.Teacherobjective)
                .ToList();

            for (int index = 0; index < sorted.Count; index++)
            {
                Chromosome chromosome = sorted[index];
                Console.WriteLine($"{index + 1,4} | {chromosome.Fitness.StudentObjective,13} | {chromosome.Fitness.Teacherobjective,14} | {chromosome.NoOfConflicts,9}");
            }
        }
    }
}

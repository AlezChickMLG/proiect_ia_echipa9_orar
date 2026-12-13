using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;

namespace NSGAIINonForms.Algorithm
{
    public class Population
    {
        public int PopulationSize { get; set; }

        public Chromosome[] Chromosomes { get; set; }

        // datele sunt incarcate o singura data (in Program) si primite aici
        public DateOrar DateOrar { get; set; }

        // populatie initiala: populationSize cromozomi aleatori, fiecare cu ProblemSize gene
        public Population(DateOrar dateOrar, int populationSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            Chromosomes = new Chromosome[populationSize];

            for (int chromosomeIndex = 0; chromosomeIndex < populationSize; chromosomeIndex++)
            {
                Chromosomes[chromosomeIndex] = new Chromosome(DateOrar, DateOrar.ProblemSize());
            }
        }

        // populatie din cromozomi existenti (ex. copiii sau parintii selectati)
        public Population(DateOrar dateOrar, Chromosome[] chromosomes, int populationSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            Chromosomes = new Chromosome[populationSize];
                
            for (int i = 0; i < populationSize; i++)
            {
                Chromosomes[i] = chromosomes[i];
            }
        }

        public void Evaluate()
        {
            foreach (Chromosome chromosome in Chromosomes)
            {
                chromosome.Evaluate(DateOrar);
            }
        }

        //public List<List<Chromosome> FastNonDominatedSort(DateOrar dateOrar)
        //{
        //    // The number of chromosomes each chromosome dominates
        //    List<int> InferiorChromosomesOfChromosome = new();

        //    // The number of chromosomes each 
        //    List<int> 
        //    foreach (Chromosome chromosome in Chromosomes)
        //    {
        //        foreach (Chromosome subChromosome in Chromosomes)
        //        {

        //        }
        //    }
        //}
    }
}

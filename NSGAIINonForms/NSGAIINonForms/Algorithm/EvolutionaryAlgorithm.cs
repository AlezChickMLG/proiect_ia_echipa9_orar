using System;
using System.Collections.Generic;
using System.Text;
using OrarNsga2;

namespace NSGAIINonForms.Algorithm
{
    public class EvolutionaryAlgorithm
    {
        private Random _rand { get; set; } = new();

        public DateOrar dateOrar { get; set; }

        public EvolutionaryAlgorithm(DateOrar dateOrar)
        {
            this.dateOrar = dateOrar;
        }

        public EvolutionaryAlgorithm(string path)
        {
            this.dateOrar = DateOrar.IncarcaDinFisier(path);
        }
        
    }
}

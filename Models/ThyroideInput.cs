namespace Agent_AI_Medical.Models
{
    public class ThyroideInput
    {
        // Numériques
        public float Age { get; set; }
        public float Stage { get; set; }

        // Binaires
        public int Sexe { get; set; }  // 1 = Homme, 0 = Femme
        public int Smoking_Yes { get; set; }
        public int Hx_Smoking { get; set; }
        public int Hx_Radiothreapy { get; set; }
        public int Adenopathy { get; set; }
        public int Recurred { get; set; }
        public int T { get; set; } 
        public int N { get; set; } 
        public int M { get; set; }
        public int Focality { get; set; }

        // Catégories One-Hot (Strings, on les convertira en One-Hot dans le Controller)
        public string ThyroidFunction { get; set; } // Euthyroid, Clinical Hyperthyroidism, ...
        public string PhysicalExamination { get; set; } // Single nodular goiter-left, etc.
        public string Pathology { get; set; } // Papillary, Follicular...
        

        public string Response { get; set; } // Excellent, Indeterminate...
    }
}

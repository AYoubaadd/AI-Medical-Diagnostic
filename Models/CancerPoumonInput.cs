using System.ComponentModel.DataAnnotations;

namespace Agent_AI_Medical.Models
{
    public class CancerPoumonInput
    {
        [Required]
        [Display(Name = "Sexe")]
        public int Sexe { get; set; } // 1 = Homme, 0 = Femme

        [Required]
        [Display(Name = "Âge")]
        public int Age { get; set; }

        [Required]
        [Display(Name = "Tabagisme")]
        public int Smoking { get; set; }

        [Required]
        [Display(Name = "Doigts Jaunes")]
        public int Yellow_Fingers { get; set; }

        [Required]
        [Display(Name = "Anxiété")]
        public int Anxiety { get; set; }

        [Required]
        [Display(Name = "Pression des Pairs")]
        public int Peer_Pressure { get; set; }

        [Required]
        [Display(Name = "Maladie Chronique")]
        public int Chronic_Disease { get; set; }

        [Required]
        [Display(Name = "Fatigue")]
        public int Fatigue { get; set; }

        [Required]
        [Display(Name = "Allergie")]
        public int Allergy { get; set; }

        [Required]
        [Display(Name = "Sifflement Respiratoire")]
        public int Wheezing { get; set; }

        [Required]
        [Display(Name = "Consommation d'Alcool")]
        public int Alcohol_Consuming { get; set; }

        [Required]
        [Display(Name = "Toux")]
        public int Coughing { get; set; }

        [Required]
        [Display(Name = "Essoufflement")]
        public int Shortness_Of_Breath { get; set; }

        [Required]
        [Display(Name = "Difficulté à Avaler")]
        public int Swallowing_Difficulty { get; set; }

        [Required]
        [Display(Name = "Douleur Thoracique")]
        public int Chest_Pain { get; set; }
    }
}

using Agent_AI_Medical.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Linq;


using SixLabors.ImageSharp;
using System.Drawing.Drawing2D;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Tesseract;
using iTextSharp.text.pdf.parser;
using System.Text.RegularExpressions;
using System.Text.Json;
using System;









namespace Agent_AI_Medical.Controllers
{

    [Authorize]
    public class DiagnosticController : Controller
    {

        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Correlation
        /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


        private readonly IWebHostEnvironment _env;

        public DiagnosticController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpGet]
        private List<Correlations> GetCorrelations(string maladie, double probabilite)
        {
            if (probabilite < 0.5) { 
                
                return new List<Correlations>();
            }

            string filePath = System.IO.Path.Combine(_env.WebRootPath, "data", "correlations.json");

            if (!System.IO.File.Exists(filePath)) {
                
                return new List<Correlations>();
            }
            string jsonContent = System.IO.File.ReadAllText(filePath);
            List<Correlations> correlations = JsonSerializer.Deserialize<List<Correlations>>(jsonContent);

            // affichage de contenu de correlations
            Console.WriteLine(correlations);
            return correlations
                .Where(c => c != null && !string.IsNullOrEmpty(c.Source) &&
                            c.Source.Equals(maladie, StringComparison.OrdinalIgnoreCase))
                .ToList();

        }



        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// UploadDocument
        /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        [HttpPost]
        public IActionResult UploadDocument(IFormFile document)
        {
            if (document == null || document.Length == 0)
            {
                return Json(new { success = false, message = "Aucun fichier uploadé." });
            }

            string extractedText = string.Empty;

            try
            {
                // Vérifie si c'est un PDF
                if (document.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    using var reader = new iTextSharp.text.pdf.PdfReader(document.OpenReadStream());
                    for (int i = 1; i <= reader.NumberOfPages; i++)
                    {
                        extractedText += iTextSharp.text.pdf.parser.PdfTextExtractor.GetTextFromPage(reader, i) + "\n";
                    }
                }
                else
                {
                    // OCR via Tesseract pour les images
                    using var engine = new Tesseract.TesseractEngine(@"./tessdata", "fra", Tesseract.EngineMode.Default);
                    using var img = Pix.LoadFromMemory(ReadFully(document.OpenReadStream()));
                    using var page = engine.Process(img);
                    extractedText = page.GetText();
                }

                // Parsing intelligent
                var result = ExtractFields(extractedText);

                return new JsonResult(result); 
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Erreur serveur : " + ex.Message });
            }
        }

        private DepressionInput ExtractFields(string text)
        {
            var result = new DepressionInput();

            try
            {
                // Age
                var ageMatch = Regex.Match(text, @"Age\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (ageMatch.Success && float.TryParse(ageMatch.Groups[1].Value, out float age))
                    result.Age = age;

                // Sexe
                var sexeMatch = Regex.Match(text, @"Sexe\s*[:\-]?\s*(Homme|Femme\d+)", RegexOptions.IgnoreCase);
                if (sexeMatch.Success)
                {
                    var value = sexeMatch.Groups[1].Value.Trim().ToLower();
                    if (value == "homme")
                        result.Sexe = 1;
                    else if (value == "femme")
                    {
                        result.Sexe = 0;
                    }
                    else
                        result.Sexe = -1; // Inconnu
                }
               
                // Profession
                if (text.Contains("Étudiant", StringComparison.OrdinalIgnoreCase))
                    result.Profession = 1;
                else if (text.Contains("Employé", StringComparison.OrdinalIgnoreCase))
                    result.Profession = 2;

                // AcademicPressure
                var acadMatch = Regex.Match(text, @"Pression académique\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (acadMatch.Success && float.TryParse(acadMatch.Groups[1].Value, out float acad))
                    result.AcademicPressure = acad;

                // WorkPressure
                var workMatch = Regex.Match(text, @"Pression travail\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (workMatch.Success && float.TryParse(workMatch.Groups[1].Value, out float work))
                    result.WorkPressure = work;

                // CGPA
                var cgpaMatch = Regex.Match(text, @"CGPA\s*[:\-]?\s*(\d+\.?\d*)", RegexOptions.IgnoreCase);
                if (cgpaMatch.Success && float.TryParse(cgpaMatch.Groups[1].Value, out float cgpa))
                    result.CGPA = cgpa;

                // StudySatisfaction
                var studySatMatch = Regex.Match(text, @"Satisfaction études\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (studySatMatch.Success && float.TryParse(studySatMatch.Groups[1].Value, out float studySat))
                    result.StudySatisfaction = studySat;

                // JobSatisfaction
                var jobSatMatch = Regex.Match(text, @"Satisfaction travail\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (jobSatMatch.Success && float.TryParse(jobSatMatch.Groups[1].Value, out float jobSat))
                    result.JobSatisfaction = jobSat;

                // SleepDuration
                var sleepMatch = Regex.Match(text, @"Sommeil\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (sleepMatch.Success && float.TryParse(sleepMatch.Groups[1].Value, out float sleep))
                    result.SleepDuration = sleep;

                // DietaryHabits
                if (text.Contains("saines", StringComparison.OrdinalIgnoreCase))
                    result.DietaryHabits = 1;
                else if (text.Contains("malsaines", StringComparison.OrdinalIgnoreCase))
                    result.DietaryHabits = 0;

                // Degree
                if (text.Contains("Licence", StringComparison.OrdinalIgnoreCase))
                    result.Degree = 1;
                else if (text.Contains("Master", StringComparison.OrdinalIgnoreCase))
                    result.Degree = 2;
                else if (text.Contains("Doctorat", StringComparison.OrdinalIgnoreCase))
                    result.Degree = 3;

                // SuicidalThoughts
                var suicidalMatch = Regex.Match(text, @"Pensées\s*suicidaires\s*[:\-]?\s*(oui|non|\d+)", RegexOptions.IgnoreCase);
                if (suicidalMatch.Success)
                {
                    var value = suicidalMatch?.Groups[1].Value.Trim().ToLower();
                    // Si c’est "oui" ou un nombre > 0
                    if (value == "oui" || (int.TryParse(value, out int num) && num > 0))
                    {
                        result.SuicidalThoughts = 1;
                    }
                    else
                    {
                        result.SuicidalThoughts = 0;
                    }

                }
                // par défaut s'il n'y a rien dans le texte
                else
                    result.SuicidalThoughts = 0;

                // WorkStudyHours
                var hoursMatch = Regex.Match(text, @"Heures travail/études\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (hoursMatch.Success && float.TryParse(hoursMatch.Groups[1].Value, out float hours))
                    result.WorkStudyHours = hours;

                // FinancialStress
                var stressMatch = Regex.Match(text, @"Stress financier\s*[:\-]?\s*(\d+)", RegexOptions.IgnoreCase);
                if (stressMatch.Success && float.TryParse(stressMatch.Groups[1].Value, out float finStress))
                    result.FinancialStress = finStress;

                // FamilyHistory
                if (text.Contains("Antécédent familial", StringComparison.OrdinalIgnoreCase))
                    result.FamilyHistory = 1;
                else
                    result.FamilyHistory = 0;

                // Affichage pour tester
                Console.WriteLine($"Age: {result.Age}");
                Console.WriteLine($"Sexe: {result.Sexe}");
                Console.WriteLine($"Profession: {result.Profession}");
                Console.WriteLine($"AcademicPressure: {result.AcademicPressure}");
                Console.WriteLine($"WorkPressure: {result.WorkPressure}");
                Console.WriteLine($"CGPA: {result.CGPA}");
                Console.WriteLine($"StudySatisfaction: {result.StudySatisfaction}");
                Console.WriteLine($"JobSatisfaction: {result.JobSatisfaction}");
                Console.WriteLine($"SleepDuration: {result.SleepDuration}");
                Console.WriteLine($"DietaryHabits: {result.DietaryHabits}");
                Console.WriteLine($"Degree: {result.Degree}");
                Console.WriteLine($"SuicidalThoughts: {result.SuicidalThoughts}");
                Console.WriteLine($"WorkStudyHours: {result.WorkStudyHours}");
                Console.WriteLine($"FinancialStress: {result.FinancialStress}");
                Console.WriteLine($"FamilyHistory: {result.FamilyHistory}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur extraction : {ex.Message}");
            }

            return result;
        }



        private byte[] ReadFully(Stream input)
        {
            using MemoryStream ms = new MemoryStream();
            input.CopyTo(ms);
            return ms.ToArray();
        }



    /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    /// Cardiaque
    /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        private readonly string _modelPathCardiaque = "wwwroot/models/cardiaque.onnx";
        [HttpGet]
        public IActionResult Cardiaque() => View();
        [HttpPost]
        public IActionResult Cardiaque(CardiaqueInput input)
        {
            using var session = new InferenceSession(_modelPathCardiaque);
            // Préparer les données pour le modèle
            var inputTensor = new DenseTensor<float>(new[]
            {
                input.Age,
                input.Sexe == "Homme" ? 1f : 0f,
                input.Thoracique,
                input.Pression,
                input.Cholesterol,
                input.Glycemie,
                input.ECG,
                input.Frequence,
                input.Angine,
                input.Oldpeak,
                input.Pente,
                input.Nombre,
                input.Thalassemia
            }, new[] { 1, 13 });

            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", inputTensor)
            };

            // Classes pour la maladie cardiaque
            var classes = new[] { "PAS_CARDIAQUE", "CARDIAQUE" };

            // Exécuter l’inférence
            using var results = session.Run(inputs);

            // Récupérer la sortie "probabilities"
            var outputTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
            var probabilities = outputTensor.ToArray();

            // Identifier la classe prédite
            int predictedIndex = Array.IndexOf(probabilities, probabilities.Max());
            var predictedClass = classes[predictedIndex];
            var confidence = probabilities[predictedIndex] * 100;

            // Construire le message HTML
            var sb = new StringBuilder();
            sb.Append("<div class='card shadow-lg mt-4'>");
            sb.Append("<div class='card-header bg-primary text-white'>");
            sb.Append("<h5 class='mb-0'>Résultat Diagnostic Maladie Cardiaque</h5>");
            sb.Append("</div><div class='card-body'>");
            sb.Append($"<p><strong>Classe prédite :</strong> " +
                      $"<span class='badge {(predictedClass == "CARDIAQUE" ? "bg-danger" : "bg-success")}'>{predictedClass}</span></p>");
            sb.Append($"<p><strong>Confiance :</strong> {confidence:F2}%</p>");
            sb.Append("<p><strong>Probabilités détaillées :</strong></p>");
            sb.Append("<table class='table table-striped table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
            for (int i = 0; i < classes.Length; i++)
            {
                sb.Append($"<tr><td>{classes[i]}</td><td>{probabilities[i] * 100:F2}%</td></tr>");
            }
            sb.Append("</tbody></table>");
            sb.Append("</div></div>");

            // Passer le résultat à la vue
            ViewBag.Result = sb.ToString();

            return View();
        }

        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Thyroide
        /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        private readonly string _modelPathThyroide = "wwwroot/models/thyroid.onnx";
        [HttpGet]
        public IActionResult Thyroide() => View();
        [HttpPost]
        public IActionResult Thyroide(ThyroideInput input)
        {
            using var session = new InferenceSession(_modelPathThyroide);

            // Préparer les données pour le modèle

            float[] thyroidFunctionOneHot = input.ThyroidFunction switch
            {
                "Euthyroid" => new float[] { 1f, 0f, 0f, 0f },
                "Clinical Hyperthyroidism" => new float[] { 0f, 1f, 0f, 0f },
                "Subclinical Hyperthyroidism" => new float[] { 0f, 0f, 1f, 0f },
                "Clinical Hypothyroidism" => new float[] { 0f, 0f, 0f, 1f },
                _ => new float[] { 0f, 0f, 0f, 0f }
            };
            float[] physicalExaminationOneHot = input.PhysicalExamination switch
            {
                "Single nodular goiter-left" => new float[] { 1f, 0f, 0f, 0f, 0f, 0f, 0f },
                "Single nodular goiter-right" => new float[] { 0f, 1f, 0f, 0f, 0f, 0f, 0f },
                "Multinodular goiter" => new float[] { 0f, 0f, 1f, 0f, 0f, 0f, 0f },
                "Diffuse goiter" => new float[] { 0f, 0f, 0f, 1f, 0f, 0f, 0f },
                "No palpable mass" => new float[] { 0f, 0f, 0f, 0f, 1f, 0f, 0f },
                "Palpable diffuse mass" => new float[] { 0f, 0f, 0f, 0f, 0f, 1f, 0f },
                "No examination" => new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 1f },
                _ => new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f }
            };

            float[] pathologyOneHot = input.Pathology switch
            {
                "Papillary" => new float[] { 1f, 0f, 0f, 0f },
                "Follicular" => new float[] { 0f, 1f, 0f, 0f },
                "Medullary" => new float[] { 0f, 0f, 1f, 0f },
                "Anaplastic" => new float[] { 0f, 0f, 0f, 1f },
                _ => new float[] { 0f, 0f, 0f, 0f }
            };
            float[] ResponseOneHot = input.Response switch
            {
                "Excellent" => new float[] { 1f, 0f, 0f },
                "Indeterminate" => new float[] { 0f, 1f, 0f },
                "Biochemical Incomplete" => new float[] { 0f, 0f, 1f },
                _ => new float[] { 0f, 0f, 0f }
            };

            var features = new List<float>
            {
                input.Age,              // 1
                input.Sexe,             // 2 
                input.Smoking_Yes,      // 3
                input.Hx_Smoking,       // 4
                input.Hx_Radiothreapy   // 5
            };

            // 6 - Thyroid Function (One-Hot)
            features.AddRange(thyroidFunctionOneHot);

            // 7 - Physical Examination (One-Hot)
            features.AddRange(physicalExaminationOneHot);

            // 8 - Adenopathy
            features.Add(input.Adenopathy);

            // 9 - Pathology (One-Hot)
            features.AddRange(pathologyOneHot);

            // 10 - Focality
            features.Add(input.Focality);

            // 11 - T
            features.Add(input.T);

            // 12 - N
            features.Add(input.N);

            // 13 - M
            features.Add(input.M);

            // 14 - Stage
            features.Add(input.Stage);

            // 15 - Response (One-Hot)
            features.AddRange(ResponseOneHot);

            // 16 - Recurred
            features.Add(input.Recurred);


            var inputTensor = new DenseTensor<float>
            (
                features.ToArray(),
                new[] { 1, features.Count }
                );



            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", inputTensor)
            };

            // Exécuter l’inférence
            using var results = session.Run(inputs);
            // Récupérer la sortie "probabilities"
            var outputTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
            var probabilities = outputTensor.ToArray();
            // Classe prédite
            int predictedClass = Array.IndexOf(probabilities, probabilities.Max());
            // Passer le résultat à la vue
            ViewBag.Results = $"Classe prédite : {predictedClass}, Probabitites : {string.Join(", ", probabilities)}";

            return View();
        }

        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Depression
        /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        private readonly string _modelPathDepression = "wwwroot/models/Depression.onnx";
        [HttpGet]
        public IActionResult Depression() => View();
        [HttpPost]
        public IActionResult Depression(DepressionInput input)
        {
            using var session = new InferenceSession(_modelPathDepression);

            // Préparer les données
            var inputTensor = new DenseTensor<float>(new[]
            {
                input.Sexe,
                input.Age,
                input.Profession,
                input.AcademicPressure,
                input.WorkPressure,
                input.CGPA,
                input.StudySatisfaction,
                input.JobSatisfaction,
                input.SleepDuration,
                input.DietaryHabits,
                input.Degree,
                input.SuicidalThoughts,
                input.WorkStudyHours,
                input.FinancialStress,
                input.FamilyHistory
             }, new[] { 1, 15 });

            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", inputTensor)
            };

            // Exécuter le modèle
            using var results = session.Run(inputs);



            // Classes pour la dépression
            var classes = new[] { "Non Dépressif", "Dépressif" };

            // Récupérer les sorties
            var outputProbability = results.First(x => x.Name == "probabilities").AsEnumerable<float>().ToArray();
            var outputLabel = results.FirstOrDefault(x => x.Name == "label")?.AsEnumerable<long>().ToArray();

            // Vérifier si on a bien des valeurs
            if (outputProbability == null || outputLabel == null)
            {
                ViewBag.Result = "Erreur : Impossible de lire les résultats du modèle.";
            }
            else
            {
                var predictedLabel = outputLabel[0];
                var predictedClass = classes[predictedLabel];
                var confidence = outputProbability.Max() * 100;

                // Construire le message HTML
                var sb = new StringBuilder();
                sb.Append("<div class='card shadow-lg mt-4'>");
                sb.Append("<div class='card-header bg-primary text-white'>");
                sb.Append("<h5 class='mb-0'>Résultat Diagnostic Dépression</h5>");
                sb.Append("</div><div class='card-body'>");
                sb.Append($"<p><strong>Classe prédite :</strong> " +
                          $"<span class='badge {(predictedClass == "Dépressif" ? "bg-danger" : "bg-success")}'>{predictedClass}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {confidence:F2}%</p>");
                sb.Append("<p><strong>Probabilités détaillées :</strong></p>");
                sb.Append("<table class='table table-striped table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < classes.Length; i++)
                {
                    sb.Append($"<tr><td>{classes[i]}</td><td>{outputProbability[i] * 100:F2}%</td></tr>");
                    
                }
                sb.Append("</tbody></table>");
                sb.Append("</div></div>");

                // afficher la valeur de confidence
                Console.WriteLine(predictedClass);
                double probabilite = 0;
                if (predictedClass == "Dépressif")
                {
                     probabilite = 1;
                }
                Console.WriteLine(probabilite);
                string maladie = "Depression"; // maladie actuelle
                var correlations = GetCorrelations(maladie, probabilite);
                Console.WriteLine(correlations);
                if (correlations.Any())
                {
                    sb.Append("<div class='card mt-4 border-info shadow-sm'>");
                    sb.Append("<div class='card-header bg-info text-white'><h6 class='mb-0'>Maladies Corrélées</h6></div>");
                    sb.Append("<div class='card-body'><ul class='list-group list-group-flush'>");

                    foreach (var corr in correlations)
                    {
                        sb.Append("<li class='list-group-item'>");
                        sb.Append($"<strong>{corr.Cible}</strong> – {corr.Relation}<br>");
                        sb.Append($"<small class='text-muted'>{corr.Description} (<em>{corr.Reference}</em>)</small>");
                        sb.Append("</li>");
                    }

                    sb.Append("</ul></div></div>");
                }
                else
                {
                    sb.Append("<p class='mt-3 text-muted'><em>Aucune corrélation détectée pour cette probabilité.</em></p>");
                }
                ViewBag.Result = sb.ToString();
                
            }
            
            return View();
        }
        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Diabete
        /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        private readonly string _modelPathDiabete = "wwwroot/models/Diabete.onnx";
        [HttpGet]
        public IActionResult Diabete() => View();
        [HttpPost]
        public IActionResult Diabete(DiabeteInput input)
        {
            using var session = new InferenceSession(_modelPathDiabete);

            var inputTensor = new List<float>
            {
                input.HighBP,
                input.HighChol,
                input.CholCheck,
                (float)input.BMI,
                input.Smoker,
                input.Stroke,
                input.HeartDiseaseorAttack,
                input.PhysActivity,
                input.Fruits,
                input.Veggies,
                input.HvyAlcoholConsump,
                input.AnyHealthcare,
                input.NoDocbcCost,
                input.GenHlth,
                input.MentHlth,
                input.PhysHlth,
                input.DiffWalk,
                input.Sex,
                input.Age,
                input.Education,
                (float)input.Income

            };
            // Crée le tensor (1 ligne, 21 colonnes)
            var tensor = new DenseTensor<float>(inputTensor.ToArray(), new[] { 1, 21 });
            // Crée les inputs pour le modèle
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", tensor)
            };
            // Exécuter l’inférence
            using var results = session.Run(inputs);
            // Récupérer la sortie "probabilities"
            var outputTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
            var probabilities = outputTensor.ToArray();
            // Classe prédite
            int predictedClass = Array.IndexOf(probabilities, probabilities.Max());
            // Passer le résultat à la vue
            ViewBag.Result = $"Classe prédite : {predictedClass}, Probabilités : {string.Join(",", probabilities)}";

            return View();
        }


        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Cancer Poumon
        /// /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// 

        private readonly string _modelPathCancer = "wwwroot/models/CancerPoumon.onnx";

        [HttpGet]
        public IActionResult Cancer() => View();

        [HttpPost]
        public IActionResult Cancer(CancerPoumonInput input)
        {
            using var session = new InferenceSession(_modelPathCancer);


            var Tensor = new List<float>
            {
                input.Sexe,
                input.Age,
                input.Smoking,
                input.Yellow_Fingers,
                input.Anxiety,
                input.Peer_Pressure,
                input.Chronic_Disease,
                input.Fatigue,
                input.Allergy,
                input.Wheezing,
                input.Alcohol_Consuming,
                input.Coughing,
                input.Shortness_Of_Breath,
                input.Swallowing_Difficulty,
                input.Chest_Pain
            };

            // Crée le tensor (1 ligne, 15 colonnes)
            var inputTensor = new DenseTensor<float>(Tensor.ToArray(), new[] { 1, 15 });

            // Classes pour le cancer du poumon
            var classes = new[] { "Le Cancer n'existe pas", "Le Cancer existe" };

            // Inférence ONNX
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", inputTensor)
            };

            using var results = session.Run(inputs);

            // Récupérer le tenseur de probabilités
            var outputTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
            var probabilities = outputTensor.ToArray();

            // Identifier la classe prédite
            int predictedIndex = Array.IndexOf(probabilities, probabilities.Max());
            var predictedClass = classes[predictedIndex];
            var confidence = probabilities[predictedIndex] * 100;

            // Construire un message HTML amélioré
            var sb = new StringBuilder();
            sb.Append("<div class='card shadow-lg mt-4'>");
            sb.Append("<div class='card-header bg-primary text-white'>");
            sb.Append("<h5 class='mb-0'>Résultat Diagnostic Cancer du Poumon</h5>");
            sb.Append("</div><div class='card-body'>");
            sb.Append($"<p><strong>Classe prédite :</strong> " +
                      $"<span class='badge {(predictedClass == "Le Cancer existe" ? "bg-danger" : "bg-success")}'>{predictedClass}</span></p>");
            sb.Append($"<p><strong>Confiance :</strong> {confidence:F2}%</p>");
            sb.Append("<p><strong>Probabilités détaillées :</strong></p>");
            sb.Append("<table class='table table-striped table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
            for (int i = 0; i < classes.Length; i++)
            {
                sb.Append($"<tr><td>{classes[i]}</td><td>{probabilities[i] * 100:F2}%</td></tr>");
            }
            sb.Append("</tbody></table>");
            sb.Append("</div></div>");

            ViewBag.Result = sb.ToString();


            return View();
        
        }


        /// ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Alzheimer
        /// ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////// 
        private readonly string _modelPathAlzheimer = "wwwroot/models/Alzheimer.onnx";
        
        [HttpGet]
        public IActionResult Alzheimer() => View();

        [HttpPost]
        public async Task<IActionResult> Alzheimer(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ViewBag.Result = "Veuillez télécharger une image RMI.";
                return View();
            }

            try
            {
                // Sauvegarde temporaire
                var tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + System.IO.Path.GetExtension(file.FileName));
                using (var stream = new FileStream(tempFile, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Convertir image en tenseur
                var inputTensor = ImageToTensor(tempFile);

                // Définir les classes pour Alzheimer
                var classes = new[] { "NORMAL", "MCI", "ALZHEIMER" }; // Exemple : MCI = Mild Cognitive Impairment

                // Inférence ONNX
                using var session = new InferenceSession(_modelPathAlzheimer);
                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor("input", inputTensor)
                };

                using var results = session.Run(inputs);
                var outputTensor = results.First().AsTensor<float>();
                var probabilities = outputTensor.ToArray();

                // Trouver la classe prédite
                var predictedIndex = Array.IndexOf(probabilities, probabilities.Max());
                var predictedClass = classes[predictedIndex];
                var confidence = probabilities[predictedIndex] * 100;

                // Construire le message HTML
                var sb = new StringBuilder();
                sb.Append("<div class='card shadow-lg mt-4'>");
                sb.Append("<div class='card-header bg-primary text-white'>");
                sb.Append("<h5 class='mb-0'>Résultat Diagnostic Alzheimer</h5>");
                sb.Append("</div><div class='card-body'>");
                sb.Append($"<p><strong>Classe prédite :</strong> <span class='badge {(predictedClass == "ALZHEIMER" ? "bg-danger" : "bg-success")}'>{predictedClass}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {confidence:F2}%</p>");
                sb.Append("<p><strong>Probabilités détaillées :</strong></p>");
                sb.Append("<table class='table table-striped table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < classes.Length; i++)
                {
                    sb.Append($"<tr><td>{classes[i]}</td><td>{probabilities[i] * 100:F2}%</td></tr>");
                }
                sb.Append("</tbody></table>");
                sb.Append("</div></div>");

                ViewBag.Result = sb.ToString();

                System.IO.File.Delete(tempFile);
            }
            catch (Exception ex)
            {
                ViewBag.Result = $"Erreur lors de la prédiction : {ex.Message}";
            }

            return View();
        }

        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Tuberculose
        /// /// ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////// 
        private readonly string _modelPathTuberculose = "wwwroot/models/Tuberculose.onnx";
        [HttpGet]
        public IActionResult Tuberculose() => View();

        [HttpPost]
        public async Task<IActionResult> Tuberculose(IFormFile PoumonImage)
        {
            if (PoumonImage == null || PoumonImage.Length == 0)
            {
                ViewBag.Result = "Veuillez télécharger une image RMI.";
                return View();
            }

            try
            {
                // Sauvegarde temporaire
                var tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + System.IO.Path.GetExtension(PoumonImage.FileName));
                using (var stream = new FileStream(tempFile, FileMode.Create))
                {
                    await PoumonImage.CopyToAsync(stream);
                }

                // Convertir image en tenseur
                var inputTensor = ImageToTensor(tempFile);

                var classes = new[] { "NORMAL", "PNEUMONIA", "TUBERCULOSIS" };

                // Inférence ONNX
                using var session = new InferenceSession(_modelPathTuberculose);
                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor("input", inputTensor)
                };

                using var results = session.Run(inputs);
                var outputTensor = results.First().AsTensor<float>();
                var probabilities = outputTensor.ToArray();

                // Trouver la classe prédite
                var predictedIndex = Array.IndexOf(probabilities, probabilities.Max());
                var predictedClass = classes[predictedIndex];
                var confidence = probabilities[predictedIndex] * 100;

                // Construire le message HTML
                var sb = new StringBuilder();
                sb.Append("<div class='card shadow-lg mt-4'>");
                sb.Append("<div class='card-header bg-primary text-white'>");
                sb.Append("<h5 class='mb-0'>Résultat Diagnostic Tuberculose</h5>");
                sb.Append("</div><div class='card-body'>");
                sb.Append($"<p><strong>Classe prédite :</strong> <span class='badge {(predictedClass == "TUBERCULOSIS" ? "bg-danger" : "bg-success")}'>{predictedClass}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {confidence:F2}%</p>");
                sb.Append("<p><strong>Probabilités détaillées :</strong></p>");
                sb.Append("<table class='table table-striped table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < classes.Length; i++)
                {
                    sb.Append($"<tr><td>{classes[i]}</td><td>{probabilities[i] * 100:F2}%</td></tr>");
                }
                sb.Append("</tbody></table>");
                sb.Append("</div></div>");

                ViewBag.Result = sb.ToString();

                System.IO.File.Delete(tempFile);
            }
            catch (Exception ex)
            {
                ViewBag.Result = $"Erreur lors de la prédiction : {ex.Message}";
            }

            return View();
        }

        /// ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// ImageToTensor
        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////       
        private Tensor<float> ImageToTensor(string imagePath, int width = 224, int height = 224)
        {
            using var bitmap = new Bitmap(imagePath);
            using var resized = new Bitmap(width, height);

            using (var g = Graphics.FromImage(resized))
            {
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(bitmap, 0, 0, width, height);
            }

            var tensor = new DenseTensor<float>(new[] { 1, height, width, 3 });

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var pixel = resized.GetPixel(x, y);
                    tensor[0, y, x, 0] = pixel.R / 255f;
                    tensor[0, y, x, 1] = pixel.G / 255f;
                    tensor[0, y, x, 2] = pixel.B / 255f;
                }
            }

            return tensor;
        }


        /// ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// HepatiteC
        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        private readonly string _modelPathHepatiteC = "wwwroot/models/Hepatite.onnx";
        [HttpGet]
        public IActionResult HepatiteC() => View();
        [HttpPost]
        public IActionResult HepatiteC(HepatiteCInput input)
        {
            if (input == null)
            {
                ViewBag.Result = "Veuillez fournir des données valides.";
                return View();
            }

            try
            {
                using var session = new InferenceSession(_modelPathHepatiteC);

                // Préparer les données pour le modèle
                var inputTensor = new DenseTensor<float>(new[]
                {
            input.Age,
            input.Sexe,
            input.Albumine,
            input.PhosphataseAlcaline,
            input.AlanineAminotransferase,
            input.AspartateAminotransferase,
            input.Bilirubine,
            input.Cholinesterase,
            input.Cholesterol,
            input.Creatinine,
            input.GammaGlutamyltransferase,
            input.ProteineTotale
        }, new[] { 1, 12 });

                var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input", inputTensor)
        };

                using var results = session.Run(inputs);

                // Récupérer les probabilités
                var outputTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
                var probabilities = outputTensor.ToArray();

                // Tes labels
                string[] labels = {
                    "Blood Donor",
                    "Suspect Blood Donor",
                    "Hepatitis",
                    "Fibrosis",
                    "Cirrhosis"
                };

                // Index de la classe prédite
                int bestIndex = Array.IndexOf(probabilities, probabilities.Max());
                int predictedClass = Array.IndexOf(probabilities, probabilities.Max());
                // Construire le message clair pour l'utilisateur
                string prediction = labels[bestIndex];
                ViewBag.Result = $@"
                                    <div class='card shadow-lg mt-4'>
                                      <div class='card-header bg-primary text-white'>
                                        <h5 class='mb-0'>Résultat du Diagnostic Hépatite C</h5>
                                      </div>
                                      <div class='card-body'>
                                        <p><strong>Classe prédite :</strong> 
                                            <span class='badge bg-success'>{prediction}</span>
                                        </p>
                                        <p><strong>Confiance :</strong> {probabilities.Max():P2}</p>
                                        <p><strong>Classes possibles :</strong></p>
                                        <table class='table table-striped table-sm'>
                                          <thead>
                                            <tr>
                                              <th>Classe</th>
                                              <th>Probabilité</th>
                                            </tr>
                                          </thead>
                                          <tbody>
                                            {string.Join("", probabilities.Select((p, i) =>
                                              $"<tr><td>{labels[i]}</td><td>{p:P2}</td></tr>"))}
                                          </tbody>
                                        </table>
                                      </div>
                                    </div>";


            }
            catch (Exception ex)
            {
                ViewBag.Result = $"Erreur lors de la prédiction : {ex.Message}";
            }

            return View();
        }



        /// ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// Hypertension
        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        private readonly string _modelPathHypertension = "wwwroot/models/Hypertension.onnx";
        [HttpGet]
        public IActionResult Hypertension() => View();
        [HttpPost]
        public IActionResult Hypertension(HypertensionInput input)
        {
            if (input == null)
            {
                ViewBag.Result("Veuillez fournir des données valides.");
                return View();
            }
            try
            {
                using var session = new InferenceSession(_modelPathHypertension);

                var inputTensor = new DenseTensor<float>(new[] {
                    (float)input.Sexe,
                    (float)input.Age,
                    (float)input.CurrentSmoker,
                    (float)(input.CigsPerDay ?? 0f),
                    (float)(input.BPMeds ?? 0f),
                    (float)(input.Diabetes ?? 0f),
                    (float)(input.TotChol ?? 0f),
                    (float)(input.SysBP ?? 0f),
                    (float)(input.DiaBP ?? 0f),
                    (float)(input.BMI ?? 0f),
                    (float)(input.HeartRate ?? 0f),
                    (float)(input.Glucose ?? 0f)

                 }, new[] { 1, 12 });


                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor("input", inputTensor)
                };

                using var results = session.Run(inputs);
                // Récupérer les probabilités
                var probOutput = results.FirstOrDefault(x => x.Name == "probabilities");
                var probabilities = probOutput?.AsTensor<float>()?.ToArray() ?? Array.Empty<float>();

                if (probabilities.Length == 2)
                {
                    // Classes hypertension
                    var classes = new[] { "Pas d'hypertension", "Hypertension" };

                    // Trouver la classe prédite
                    var predictedIndex = probabilities[0] > probabilities[1] ? 0 : 1;
                    var predictedClass = classes[predictedIndex];
                    var confidence = probabilities[predictedIndex] * 100;

                    // Construire le message stylé
                    var sb = new StringBuilder();
                    sb.Append("<div class='card shadow-lg mt-4'>");
                    sb.Append("<div class='card-header bg-primary text-white'>");
                    sb.Append("<h5 class='mb-0'>Résultat Diagnostic Hypertension</h5>");
                    sb.Append("</div><div class='card-body'>");
                    sb.Append($"<p><strong>Classe prédite :</strong> <span class='badge {(predictedIndex == 1 ? "bg-danger" : "bg-success")}'>{predictedClass}</span></p>");
                    sb.Append($"<p><strong>Confiance :</strong> {confidence:F2}%</p>");
                    sb.Append("<p><strong>Probabilités détaillées :</strong></p>");
                    sb.Append("<ul>");
                    for (int i = 0; i < classes.Length; i++)
                    {
                        sb.Append($"<li>{classes[i]} : {probabilities[i] * 100:F2}%</li>");
                    }
                    sb.Append("</ul>");
                    sb.Append("</div></div>");

                    ViewBag.Result = sb.ToString();

                }
            }
            catch (Exception ex)
            {
                ViewBag.Result = $"Erreur lors de la prédiction : {ex.Message}";
            }

        

                return View();
        }

        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// General
        /// //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        [HttpGet]
        public IActionResult General() => View();

        [HttpPost]
        public IActionResult General(GeneralInput input)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Result = "Veuillez remplir correctement tous les champs.";
                return View(input);
            }

            var sbGlobal = new StringBuilder();
            sbGlobal.Append("<h4>🔎 Résultats du Diagnostic Général</h4>");
            sbGlobal.Append("<div class='accordion' id='resultsAccordion'>");

            // ---- Helper lambda to wrap each prediction's HTML block and errors ----
            void AppendResult(string title, Func<string> predictFunc)
            {
                sbGlobal.Append("<div class='card mb-3'><div class='card-header bg-light'>");
                sbGlobal.Append($"<strong>{title}</strong>");
                sbGlobal.Append("</div><div class='card-body'>");
                try
                {
                    var html = predictFunc();
                    sbGlobal.Append(html);
                }
                catch (Exception ex)
                {
                    sbGlobal.Append($"<div class='alert alert-danger'>Erreur prediction {title} : {System.Net.WebUtility.HtmlEncode(ex.Message)}</div>");
                }
                sbGlobal.Append("</div></div>");
            }

            // ----------------- Cancer du poumon -----------------
            AppendResult("Cancer du Poumon", () =>
            {
                // Build input vector same as Cancer() action
                var vec = new List<float>
        {
            input.Sexe,
            input.AGE,
            input.SMOKING,
            input.YELLOW_FINGERS,
            input.ANXIETY,
            input.PEER_PRESSURE,
            input.CHRONIC_DISEASE,
            input.FATIGUE,
            input.ALLERGY,
            input.WHEEZING,
            input.ALCOHOL_CONSUMING,
            input.COUGHING,
            input.SHORTNESS_OF_BREATH,
            input.SWALLOWING_DIFFICULTY,
            input.CHEST_PAIN
        };
                using var session = new InferenceSession(_modelPathCancer);
                var inputTensor = new DenseTensor<float>(vec.ToArray(), new[] { 1, vec.Count });
                var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("input", inputTensor) };
                using var results = session.Run(inputs);
                var outTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
                var probs = outTensor.ToArray();
                var classes = new[] { "Le Cancer n'existe pas", "Le Cancer existe" };
                int predIdx = Array.IndexOf(probs, probs.Max());
                var predClass = classes[predIdx];
                var conf = probs[predIdx] * 100;
                // build html
                var sb = new StringBuilder();
                sb.Append($"<p><strong>Prédiction :</strong> <span class='badge {(predIdx == 1 ? "bg-danger" : "bg-success")}'>{predClass}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {conf:F2}%</p>");
                sb.Append("<table class='table table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < classes.Length; i++) sb.Append($"<tr><td>{classes[i]}</td><td>{probs[i] * 100:F2}%</td></tr>");
                sb.Append("</tbody></table>");
                return sb.ToString();
            });

            // ----------------- Hépatite -----------------
            AppendResult("Hépatite C", () =>
            {
                var vec = new[]
                {
            
            input.AGE,
            input.Sexe,
            input.Hepatite_Albumine,
            input.Hepatite_PhosphataseAlcaline,
            input.Hepatite_AlanineAminotransferase,
            input.Hepatite_AspartateAminotransferase,
            input.Hepatite_Bilirubine,
            input.Hepatite_Cholinesterase,
            input.Hepatite_Cholesterol,
            input.Hepatite_Creatinine,
            input.Hepatite_GammaGlutamyltransferase,
            input.Hepatite_ProteineTotale
        };
                using var session = new InferenceSession(_modelPathHepatiteC);
                var t = new DenseTensor<float>(vec, new[] { 1, vec.Length });
                var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("input", t) };
                using var results = session.Run(inputs);
                var outTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
                var probs = outTensor.ToArray();
                string[] labels = { "Blood Donor", "Suspect Blood Donor", "Hepatitis", "Fibrosis", "Cirrhosis" };
                int best = Array.IndexOf(probs, probs.Max());
                var sb = new StringBuilder();
                sb.Append($"<p><strong>Prédiction :</strong> <span class='badge bg-info'>{labels[best]}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {probs.Max():P2}</p>");
                sb.Append("<table class='table table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < labels.Length; i++) sb.Append($"<tr><td>{labels[i]}</td><td>{probs[i]:P2}</td></tr>");
                sb.Append("</tbody></table>");
                return sb.ToString();
            });

            // ----------------- Cardiaque (utilise ton modèle Cardiaque ou Hypertension selon config) -----------------
            AppendResult("Cardiaque", () =>
            {
                // Use Cardiaque model path
                var vec = new List<float>
        {
            
            input.AGE,
            input.Sexe,
            input.Cardiaque_Thoracique,
            input.Cardiaque_Pression,
            input.Cardiaque_Cholesterol,
            input.Cardiaque_Glycemie,
            input.Cardiaque_ECG,
            input.Cardiaque_Frequence,
            input.Cardiaque_Angine,
            input.Cardiaque_Oldpeak,
            input.Cardiaque_Pente,
            input.Cardiaque_Nombre,
            input.Cardiaque_Thalassemia
        };
                using var session = new InferenceSession(_modelPathCardiaque);
                var t = new DenseTensor<float>(vec.ToArray(), new[] { 1, vec.Count });
                var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("input", t) };
                using var results = session.Run(inputs);
                var outTensor = results.First(x => x.Name == "probabilities").AsTensor<float>();
                var probs = outTensor.ToArray();
                var classes = new[] { "PAS_CARDIAQUE", "CARDIAQUE" };
                int predIdx = Array.IndexOf(probs, probs.Max());
                var predClass = classes[predIdx];
                var conf = probs[predIdx] * 100;
                var sb = new StringBuilder();
                sb.Append($"<p><strong>Prédiction :</strong> <span class='badge {(predIdx == 1 ? "bg-danger" : "bg-success")}'>{predClass}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {conf:F2}%</p>");
                sb.Append("<table class='table table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < classes.Length; i++) sb.Append($"<tr><td>{classes[i]}</td><td>{probs[i] * 100:F2}%</td></tr>");
                sb.Append("</tbody></table>");
                return sb.ToString();
            });

            // ----------------- Dépression -----------------
            AppendResult("Dépression", () =>
            {
                var vec = new DenseTensor<float>(new[]
                {
            
            input.Sexe,
            input.AGE,
            (float)input.Dep_Profession,
            (float)input.Dep_FinancialStress,
            0f, // WorkPressure not provided -> 0
            input.Dep_CGPA,
            0f, // StudySatisfaction
            0f, // JobSatisfaction
            (float)input.Dep_SleepDuration,
            (float)input.Dep_DietaryHabits,
            0f, // Degree
            (float)input.Dep_SuicidalThoughts,
            (float)input.Dep_WorkStudyHours,
            (float)input.Dep_FinancialStress,
            (float)input.Dep_FamilyHistory
        }, new[] { 1, 15 });

                using var session = new InferenceSession(_modelPathDepression);
                var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("input", vec) };
                using var results = session.Run(inputs);
                var probs = results.First(x => x.Name == "probabilities").AsEnumerable<float>().ToArray();
                var labels = new[] { "Non Dépressif", "Dépressif" };
                int pred = Array.IndexOf(probs, probs.Max());
                var sb = new StringBuilder();
                sb.Append($"<p><strong>Prédiction :</strong> <span class='badge {(pred == 1 ? "bg-danger" : "bg-success")}'>{labels[pred]}</span></p>");
                sb.Append($"<p><strong>Confiance :</strong> {probs[pred] * 100:F2}%</p>");
                sb.Append("<table class='table table-sm'><thead><tr><th>Classe</th><th>Probabilité</th></tr></thead><tbody>");
                for (int i = 0; i < labels.Length; i++) sb.Append($"<tr><td>{labels[i]}</td><td>{probs[i] * 100:F2}%</td></tr>");
                sb.Append("</tbody></table>");
                return sb.ToString();
            });

            // ----------------- Diabète -----------------
        //    AppendResult("Diabète", () =>
        //    {
        //        var vec = new List<float>
        //{
        //    input.Dia_HighBP,
        //    input.Dia_HighChol,
        //    input.Dia_CholCheck,
        //    input.Dia_BMI,
        //    input.Dia_Smoker,
        //    input.Dia_Stroke,
        //    input.Dia_HeartDiseaseorAttack,
        //    input.Dia_PhysActivity,
        //    input.Dia_Fruits,
        //    input.Dia_Veggies,
        //    input.Dia_HvyAlcoholConsump,
        //    input.Dia_AnyHealthcare,
        //    input.Dia_NoDocbcCost,
        //    0f, // GenHlth not provided
        //    0f, // MentHlth
        //    0f, // PhysHlth
        //    input.Dia_DiffWalk,
        //    input.AGE,
        //    input.Sexe,
        //    input.Dia_Education,
        //    input.Dia_Income
        //};
        //        using var session = new InferenceSession(_modelPathDiabete);
        //        var t = new DenseTensor<float>(vec.ToArray(), new[] { 1, vec.Count });
        //        using var results = session.Run(new[] { NamedOnnxValue.CreateFromTensor("input", t) });
        //        var probs = results.First(x => x.Name == "probabilities").AsTensor<float>().ToArray();
        //        int pred = Array.IndexOf(probs, probs.Max());
        //        var sb = new StringBuilder();
        //        sb.Append($"<p><strong>Classe prédite :</strong> <span class='badge {(pred == 1 ? "bg-danger" : "bg-success")}'>{(pred == 1 ? "Diabète probable" : "Pas de diabète")}</span></p>");
        //        sb.Append($"<p><strong>Confiance :</strong> {probs[pred] * 100:F2}%</p>");
        //        sb.Append("</table>");
        //        return sb.ToString();
        //    });

            // ----------------- Alzheimer (image) -----------------
            AppendResult("Alzheimer (IRM)", () =>
            {
                if (input.Alzheimer_Image == null || input.Alzheimer_Image.Length == 0)
                    return "<div class='text-muted'>Aucune image fournie.</div>";

                var tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + System.IO.Path.GetExtension(input.Alzheimer_Image.FileName));
                using (var stream = new FileStream(tempFile, FileMode.Create))
                {
                    input.Alzheimer_Image.CopyTo(stream);
                }

                try
                {
                    var inputTensor = ImageToTensor(tempFile);
                    using var session = new InferenceSession(_modelPathAlzheimer);
                    using var results = session.Run(new[] { NamedOnnxValue.CreateFromTensor("input", inputTensor) });
                    var probs = results.First().AsTensor<float>().ToArray();
                    var classes = new[] { "NORMAL", "MCI", "ALZHEIMER" };
                    int pred = Array.IndexOf(probs, probs.Max());
                    var sb = new StringBuilder();
                    sb.Append($"<p><strong>Prédiction :</strong> <span class='badge {(classes[pred] == "ALZHEIMER" ? "bg-danger" : "bg-success")}'>{classes[pred]}</span></p>");
                    sb.Append($"<p><strong>Confiance :</strong> {probs[pred] * 100:F2}%</p>");
                    return sb.ToString();
                }
                finally
                {
                    if (System.IO.File.Exists(tempFile)) System.IO.File.Delete(tempFile);
                }
            });

            // ----------------- Tuberculose (image) -----------------
            AppendResult("Tuberculose (IRM Poumon)", () =>
            {
                if (input.Tuberculose_Image == null || input.Tuberculose_Image.Length == 0)
                    return "<div class='text-muted'>Aucune image fournie.</div>";

                var tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + System.IO.Path.GetExtension(input.Tuberculose_Image.FileName));
                using (var stream = new FileStream(tempFile, FileMode.Create))
                {
                    input.Tuberculose_Image.CopyTo(stream);
                }

                try
                {
                    var inputTensor = ImageToTensor(tempFile);
                    using var session = new InferenceSession(_modelPathTuberculose);
                    using var results = session.Run(new[] { NamedOnnxValue.CreateFromTensor("input", inputTensor) });
                    var probs = results.First().AsTensor<float>().ToArray();
                    var classes = new[] { "NORMAL", "PNEUMONIA", "TUBERCULOSIS" };
                    int pred = Array.IndexOf(probs, probs.Max());
                    var sb = new StringBuilder();
                    sb.Append($"<p><strong>Prédiction :</strong> <span class='badge {(classes[pred] == "TUBERCULOSIS" ? "bg-danger" : "bg-success")}'>{classes[pred]}</span></p>");
                    sb.Append($"<p><strong>Confiance :</strong> {probs[pred] * 100:F02}%</p>");
                    return sb.ToString();
                }
                finally
                {
                    if (System.IO.File.Exists(tempFile)) System.IO.File.Delete(tempFile);
                }
            });

            // ----------------- Thyroïde (simple check using Thyroid model) -----------------
            AppendResult("Thyroïde", () =>
            {
                var features = new List<float>
        {
            input.AGE,
            input.Sexe,
            input.Thyroid_Smoking,
            input.Thyroid_HxSmoking,
            input.Thyroid_HxRadiotherapy,
            input.Thyroid_Adenopathy
        };
                using var session = new InferenceSession(_modelPathThyroide);
                var t = new DenseTensor<float>(features.ToArray(), new[] { 1, features.Count });
                using var results = session.Run(new[] { NamedOnnxValue.CreateFromTensor("input", t) });
                var probs = results.First(x => x.Name == "probabilities").AsTensor<float>().ToArray();
                int pred = Array.IndexOf(probs, probs.Max());
                var sb = new StringBuilder();
                sb.Append($"<p><strong>Classe index :</strong> {pred}</p>");
                sb.Append($"<p><strong>Confiance :</strong> {probs[pred] * 100:F2}%</p>");
                return sb.ToString();
            });

            sbGlobal.Append("</div>"); // end accordion container
            ViewBag.Result = sbGlobal.ToString();

            return View(input);
        }


        public class GeneralInput
        {
            // ==============================
            // Cancer du Poumon
            // ==============================
            public int Sexe { get; set; }
            public int AGE { get; set; }
            public int SMOKING { get; set; }
            public int YELLOW_FINGERS { get; set; }
            public int ANXIETY { get; set; }
            public int PEER_PRESSURE { get; set; }
            public int CHRONIC_DISEASE { get; set; }
            public int FATIGUE { get; set; }
            public int ALLERGY { get; set; }
            public int WHEEZING { get; set; }
            public int ALCOHOL_CONSUMING { get; set; }
            public int COUGHING { get; set; }
            public int SHORTNESS_OF_BREATH { get; set; }
            public int SWALLOWING_DIFFICULTY { get; set; }
            public int CHEST_PAIN { get; set; }

            // ==============================
            //  Alzheimer (IRM)
            // ==============================
            public IFormFile Alzheimer_Image { get; set; }

            // ==============================
            // Tuberculose (IRM Poumon)
            // ==============================
            public IFormFile Tuberculose_Image { get; set; }

            // ==============================
            //  Hypertension
            // ==============================
           
            public int Hypertension_Fumeur { get; set; }
            public int Hypertension_CigsPerDay { get; set; }
            public int Hypertension_BPMeds { get; set; }
            public int Hypertension_Diabetes { get; set; }
            public float Hypertension_TotChol { get; set; }
            public float Hypertension_SysBP { get; set; }
            public float Hypertension_DiaBP { get; set; }
            public float Hypertension_BMI { get; set; }
            public int Hypertension_HeartRate { get; set; }
            public float Hypertension_Glucose { get; set; }

            // ==============================
            //  Thyroïde
            // ==============================
            
             public int Thyroid_Smoking { get; set; }
            public int Thyroid_HxSmoking { get; set; }
            public int Thyroid_HxRadiotherapy { get; set; }
            public string Thyroid_Function { get; set; }
            public string Thyroid_PhysicalExam { get; set; }
            public int Thyroid_Adenopathy { get; set; }
                

            // ==============================
            // Hépatite
            // ==============================
            
            public float Hepatite_Albumine { get; set; }
            public float Hepatite_PhosphataseAlcaline { get; set; }
            public float Hepatite_AlanineAminotransferase { get; set; }
            public float Hepatite_AspartateAminotransferase { get; set; }
            public float Hepatite_Bilirubine { get; set; }
            public float Hepatite_Cholinesterase { get; set; }
            public float Hepatite_Cholesterol { get; set; }
            public float Hepatite_Creatinine { get; set; }
            public float Hepatite_GammaGlutamyltransferase { get; set; }
            public float Hepatite_ProteineTotale { get; set; }

            // ==============================
            // Cardiaque
            // ==============================
            
            public float Cardiaque_Thoracique { get; set; }
            public float Cardiaque_Pression { get; set; }
            public float Cardiaque_Cholesterol { get; set; }
            public float Cardiaque_Glycemie { get; set; }
            public float Cardiaque_ECG { get; set; }
            public float Cardiaque_Frequence { get; set; }
            public int Cardiaque_Angine { get; set; }
            public float Cardiaque_Oldpeak { get; set; }
            public int Cardiaque_Pente { get; set; }
            public int Cardiaque_Nombre { get; set; }
            public int Cardiaque_Thalassemia { get; set; }

            // ==============================
            // Dépression
            // ==============================
            
            public int Dep_Profession { get; set; }
            public int Dep_SuicidalThoughts { get; set; }  
            public float Dep_CGPA { get; set; }
            public int Dep_SleepDuration { get; set; }
            public int Dep_DietaryHabits { get; set; }
            public int Dep_WorkStudyHours { get; set; }
            public int Dep_FinancialStress { get; set; }
            public int Dep_FamilyHistory { get; set; }

            // ==============================
            // Diabète
            // ==============================
            
            public int Dia_Education { get; set; }
            public int Dia_Income { get; set; }
            public int Dia_HighBP { get; set; }
            public int Dia_HighChol { get; set; }
            public int Dia_CholCheck { get; set; }
            public int Dia_Smoker { get; set; }
            public int Dia_Stroke { get; set; }
            public int Dia_HeartDiseaseorAttack { get; set; }
            public int Dia_PhysActivity { get; set; }
            public int Dia_Fruits { get; set; }
            public int Dia_Veggies { get; set; }
            public int Dia_HvyAlcoholConsump { get; set; }
            public int Dia_AnyHealthcare { get; set; }
            public int Dia_NoDocbcCost { get; set; }
            public int Dia_DiffWalk { get; set; }
            public float Dia_BMI { get; set; }
        }
    }
}

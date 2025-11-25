using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Linq;
using System.Threading;

public class Job
{
    public string Title { get; set; }
    public string Company { get; set; }
    public string Description { get; set; }
    public string Location { get; set; }
    public DateTime PostedDate { get; set; }
    public string Url { get; set; }
    public string ApplyUrl { get; set; }
    public int RelevanceScore { get; set; }
}

public class Cv
{
    public string FilePath { get; set; }
    public string Name { get; set; }
    public string Content { get; set; }
}

public class LinkedInJobScraper
{
    private readonly HttpClient _httpClient;

    public LinkedInJobScraper()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<List<Job>> SearchJobsAsync(string keywords, string location = "", int limit = 25)
    {
        var jobs = new List<Job>();

        try
        {
            var searchUrl = ConstructSearchUrl(keywords, location, limit);
            Console.WriteLine($"🔍 Recherche: '{keywords}' à '{location}'");

            var htmlContent = await _httpClient.GetStringAsync(searchUrl);
            jobs = ParseSearchResults(htmlContent);

            Console.WriteLine($"   📊 {jobs.Count} résultats bruts trouvés");

            // Filtrer et scorer les jobs pertinents
            var relevantJobs = new List<Job>();
            foreach (var job in jobs)
            {
                var score = CalculateJobRelevance(job);
                if (score > 0) // Seulement les jobs avec un score de pertinence > 0
                {
                    job.RelevanceScore = score;
                    relevantJobs.Add(job);
                }
            }

            Console.WriteLine($"   ✅ {relevantJobs.Count} jobs pertinents après filtrage");

            // Récupérer les détails pour les meilleurs jobs
            var detailedJobs = new List<Job>();
            foreach (var job in relevantJobs.OrderByDescending(j => j.RelevanceScore).Take(5))
            {
                try
                {
                    var detailedJob = await GetJobDetailsAsync(job);
                    detailedJob.RelevanceScore = job.RelevanceScore;
                    detailedJobs.Add(detailedJob);
                    await Task.Delay(2000); // Pause plus longue pour éviter le blocage
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   ⚠️ Erreur détails {job.Title}: {ex.Message}");
                    detailedJobs.Add(job); // Garder le job basique
                }
            }

            return detailedJobs;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur recherche: {ex.Message}");
            return jobs;
        }
    }

    public int CalculateJobRelevance(Job job)
    {
        var jobText = $"{job.Title} {job.Company}".ToLower();
        int score = 0;

        // Catégorie 1: Technologies principales (score élevé)
        var primaryTechs = new[] { ".net", "c#", "csharp", "dotnet", "asp.net", "entity framework" };
        foreach (var tech in primaryTechs)
        {
            if (jobText.Contains(tech))
            {
                score += 10;
                break; // Un seul bonus par catégorie principale
            }
        }

        // Catégorie 2: Autres technologies recherchées
        var secondaryTechs = new[] { "java", "python", "javascript", "typescript", "sql", "azure", "aws", "docker", "kubernetes" };
        foreach (var tech in secondaryTechs)
        {
            if (jobText.Contains(tech)) score += 5;
        }

        // Catégorie 3: Types de postes
        var jobTypes = new[] { "developer", "développeur", "engineer", "ingénieur", "programmer", "software" };
        foreach (var type in jobTypes)
        {
            if (jobText.Contains(type)) score += 3;
        }

        // Catégorie 4: Niveaux d'expérience
        var experienceLevels = new[] { "senior", "lead", "principal", "architect", "chef", "expérimenté" };
        foreach (var level in experienceLevels)
        {
            if (jobText.Contains(level)) score += 4;
        }

        // Catégorie 5: Stack complète
        var stackTypes = new[] { "full stack", "full-stack", "backend", "back-end", "frontend", "front-end" };
        foreach (var stack in stackTypes)
        {
            if (jobText.Contains(stack)) score += 3;
        }

        // Bonus pour l'IT général
        if (jobText.Contains("it ") || jobText.Contains(" informatique") || jobText.Contains(" technologies"))
            score += 2;

        return score;
    }

    private async Task<Job> GetJobDetailsAsync(Job basicJob)
    {
        try
        {
            var htmlContent = await _httpClient.GetStringAsync(basicJob.Url);
            var detailedJob = ParseJobDetails(htmlContent, basicJob.Url);
            detailedJob.ApplyUrl = ExtractApplyUrl(htmlContent);
            return detailedJob;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   ⚠️ Erreur détails pour {basicJob.Title}: {ex.Message}");
            return basicJob;
        }
    }

    private string ExtractApplyUrl(string htmlContent)
    {
        try
        {
            var applyPatterns = new[]
            {
                @"<a[^>]*class=[^>]*apply-button[^>]*href=""([^""]*)""[^>]*>",
                @"<a[^>]*data-tracking-control-name=[^>]*apply[^>]*href=""([^""]*)""[^>]*>",
                @"<a[^>]*href=""([^""]*apply[^""]*)""[^>]*>",
                @"<a[^>]*href=""([^""]*easy-apply[^""]*)""[^>]*>"
            };

            foreach (var pattern in applyPatterns)
            {
                var match = Regex.Match(htmlContent, pattern, RegexOptions.IgnoreCase);
                if (match.Success && match.Groups.Count > 1)
                {
                    var applyUrl = match.Groups[1].Value;
                    if (!string.IsNullOrEmpty(applyUrl))
                    {
                        if (applyUrl.StartsWith("/"))
                            return "https://www.linkedin.com" + applyUrl;
                        return applyUrl;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   ⚠️ Erreur extraction URL candidature: {ex.Message}");
        }

        return null;
    }

    private string ConstructSearchUrl(string keywords, string location, int limit)
    {
        var baseUrl = "https://www.linkedin.com/jobs-guest/jobs/api/seeMoreJobPostings/search";
        var parameters = new Dictionary<string, string>
        {
            ["keywords"] = HttpUtility.UrlEncode(keywords),
            ["location"] = HttpUtility.UrlEncode(location),
            ["start"] = "0",
            ["count"] = limit.ToString(),
            ["f_TPR"] = "r2592000", // 30 jours pour plus de résultats
            ["f_WT"] = "2", // Remote
            ["f_E"] = "4,5,6" // Mid, Senior, Director levels
        };

        var queryString = string.Join("&", parameters.Select(p => $"{p.Key}={p.Value}"));
        return $"{baseUrl}?{queryString}";
    }

    private List<Job> ParseSearchResults(string htmlContent)
    {
        var jobs = new List<Job>();

        if (string.IsNullOrEmpty(htmlContent) || htmlContent.Length < 100)
        {
            Console.WriteLine("   ⚠️ Peu de contenu HTML reçu, LinkedIn peut avoir bloqué la requête");
            return jobs;
        }

        // Pattern amélioré pour LinkedIn
        var jobPattern = @"<div class=""[^""]*base-search-card__info[^""]*"">.*?<h3[^>]*>(.*?)</h3>.*?<h4[^>]*>(.*?)</h4>.*?<a[^>]*href=""([^""]*)""[^>]*>.*?<span[^>]*class=""[^""]*job-search-card__location[^""]*"".*?>(.*?)</span>";
        var matches = Regex.Matches(htmlContent, jobPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

        Console.WriteLine($"   🔎 {matches.Count} matches trouvés dans le HTML");

        foreach (Match match in matches)
        {
            if (match.Groups.Count >= 5)
            {
                try
                {
                    var job = new Job
                    {
                        Title = CleanHtml(match.Groups[1].Value),
                        Company = CleanHtml(match.Groups[2].Value),
                        Url = match.Groups[3].Value.StartsWith("http") ? match.Groups[3].Value : "https://www.linkedin.com" + match.Groups[3].Value,
                        Location = CleanHtml(match.Groups[4].Value),
                        PostedDate = DateTime.Now,
                        RelevanceScore = 0
                    };

                    // Validation basique
                    if (!string.IsNullOrEmpty(job.Title) && job.Title.Length > 3 &&
                        !string.IsNullOrEmpty(job.Company) && job.Company.Length > 2)
                    {
                        jobs.Add(job);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   ⚠️ Erreur parsing job: {ex.Message}");
                }
            }
        }

        return jobs;
    }

    public async Task<string> FetchJobPageAsync(string jobUrl)
    {
        try
        {
            Console.WriteLine($"📄 Récupération page job: {jobUrl}");
            var response = await _httpClient.GetAsync(jobUrl);

            if (response.IsSuccessStatusCode)
            {
                var htmlContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine("✅ Page job récupérée avec succès");
                return htmlContent;
            }
            else
            {
                Console.WriteLine($"❌ Statut HTTP {response.StatusCode} pour {jobUrl}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur récupération page: {ex.Message}");
            return null;
        }
    }

    public Job ParseJobDetails(string htmlContent, string jobUrl = "")
    {
        var job = new Job { Url = jobUrl };

        try
        {
            // Titre - plusieurs patterns possibles
            var titlePatterns = new[]
            {
                @"<h1[^>]*class=[^>]*top-card-layout__title[^>]*>(.*?)</h1>",
                @"<h2[^>]*class=[^>]*top-card-layout__title[^>]*>(.*?)</h2>",
                @"<title[^>]*>(.*?)</title>"
            };

            foreach (var pattern in titlePatterns)
            {
                var match = Regex.Match(htmlContent, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    job.Title = CleanHtml(match.Groups[1].Value);
                    break;
                }
            }

            // Entreprise
            var companyPatterns = new[]
            {
                @"<a[^>]*class=[^>]*top-card-layout__company-name[^>]*>(.*?)</a>",
                @"<span[^>]*class=[^>]*top-card-layout__company-name[^>]*>(.*?)</span>"
            };

            foreach (var pattern in companyPatterns)
            {
                var match = Regex.Match(htmlContent, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    job.Company = CleanHtml(match.Groups[1].Value);
                    break;
                }
            }

            // Localisation
            var locationMatch = Regex.Match(htmlContent, @"<span[^>]*class=[^>]*top-card-layout__second-subline[^>]*>(.*?)</span>", RegexOptions.IgnoreCase);
            if (locationMatch.Success)
                job.Location = CleanHtml(locationMatch.Groups[1].Value);

            // Description
            var descMatch = Regex.Match(htmlContent, @"<div[^>]*class=[^>]*description__text[^>]*>(.*?)</div>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (descMatch.Success)
                job.Description = CleanHtml(descMatch.Groups[1].Value);

            job.PostedDate = DateTime.Now;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Erreur parsing détails: {ex.Message}");
        }

        return job;
    }

    private string CleanHtml(string html)
    {
        if (string.IsNullOrEmpty(html)) return html;

        var clean = Regex.Replace(html, "<.*?>", string.Empty)
                        .Replace("&nbsp;", " ")
                        .Replace("&amp;", "&")
                        .Replace("&lt;", "<")
                        .Replace("&gt;", ">")
                        .Replace("&quot;", "\"")
                        .Replace("\n", " ")
                        .Replace("\r", " ")
                        .Trim();

        // Supprimer les espaces multiples
        clean = Regex.Replace(clean, @"\s+", " ");

        return HttpUtility.HtmlDecode(clean);
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

public class CvManager
{
    private List<Cv> cvs = new List<Cv>();

    public void AddCv(string filePath)
    {
        try
        {
            filePath = CleanFilePath(filePath);

            Console.WriteLine($"🔍 Tentative de lecture: {filePath}");

            if (File.Exists(filePath))
            {
                var fileInfo = new FileInfo(filePath);
                Console.WriteLine($"📁 Fichier existe: {fileInfo.Length} bytes");

                if (fileInfo.Length > 0 && fileInfo.Length < 10 * 1024 * 1024) // Max 10MB
                {
                    var cv = new Cv
                    {
                        FilePath = filePath,
                        Name = Path.GetFileName(filePath),
                        Content = File.ReadAllText(filePath)
                    };
                    cvs.Add(cv);
                    Console.WriteLine($"✅ CV ajouté avec succès: {cv.Name} ({cv.Content.Length} caractères)");
                }
                else
                {
                    Console.WriteLine("❌ Fichier trop volumineux ou vide");
                }
            }
            else
            {
                Console.WriteLine("❌ Fichier non trouvé.");
                SearchForCvFile();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur: {ex.Message}");
        }
    }

    public void AddCvInteractive()
    {
        Console.WriteLine("📁 Méthode interactive de sélection de CV:");

        // Dossiers à scanner
        var commonFolders = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            Directory.GetCurrentDirectory(),
            @"C:\Temp"
        };

        List<string> allFoundFiles = new List<string>();

        Console.WriteLine("\n🔍 Recherche des fichiers CV...");

        foreach (var folder in commonFolders)
        {
            try
            {
                if (Directory.Exists(folder))
                {
                    Console.WriteLine($"\n📂 Scan du dossier: {folder}");

                    // Patterns de recherche élargis
                    var searchPatterns = new[]
                    {
                        "*cv*", "*resume*", "*curriculum*",
                        "*.pdf", "*.doc", "*.docx", "*.txt",
                        "*clement*", "*tarin*"
                    };

                    var folderFiles = new List<string>();

                    foreach (var pattern in searchPatterns)
                    {
                        try
                        {
                            var files = Directory.GetFiles(folder, pattern, SearchOption.TopDirectoryOnly);
                            folderFiles.AddRange(files);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"   ⚠️ Erreur pattern {pattern}: {ex.Message}");
                        }
                    }

                    var uniqueFiles = folderFiles.Distinct().Where(f => !allFoundFiles.Contains(f)).ToList();

                    if (uniqueFiles.Any())
                    {
                        for (int i = 0; i < uniqueFiles.Count; i++)
                        {
                            try
                            {
                                var fileInfo = new FileInfo(uniqueFiles[i]);
                                var sizeKB = fileInfo.Length / 1024;
                                Console.WriteLine($"   {allFoundFiles.Count + i + 1}. {Path.GetFileName(uniqueFiles[i])} ({sizeKB} KB)");
                                allFoundFiles.Add(uniqueFiles[i]);
                            }
                            catch
                            {
                                Console.WriteLine($"   {allFoundFiles.Count + i + 1}. {Path.GetFileName(uniqueFiles[i])} (taille inconnue)");
                                allFoundFiles.Add(uniqueFiles[i]);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erreur dossier {folder}: {ex.Message}");
            }
        }

        if (allFoundFiles.Any())
        {
            Console.Write($"\n🎯 Choisir un fichier (1-{allFoundFiles.Count}) ou 0 pour chemin manuel: ");
            if (int.TryParse(Console.ReadLine(), out int choice) && choice > 0 && choice <= allFoundFiles.Count)
            {
                AddCv(allFoundFiles[choice - 1]);
                return;
            }
        }
        else
        {
            Console.WriteLine("❌ Aucun fichier CV trouvé.");
        }

        Console.Write("\n🎯 Entrez le chemin complet du fichier CV: ");
        var manualPath = Console.ReadLine();
        if (!string.IsNullOrEmpty(manualPath))
        {
            AddCv(manualPath);
        }
    }

    public void ListCvs()
    {
        Console.WriteLine("\n📄 CVs stockés:");
        if (cvs.Count == 0)
        {
            Console.WriteLine("   Aucun CV ajouté pour le moment.");
            return;
        }

        for (int i = 0; i < cvs.Count; i++)
        {
            var cv = cvs[i];
            Console.WriteLine($"   {i + 1}. {cv.Name}");
            Console.WriteLine($"      📍 Emplacement: {cv.FilePath}");
            Console.WriteLine($"      📏 Taille: {cv.Content.Length} caractères");
            Console.WriteLine($"      👤 Nom détecté: {ExtractNameFromCv(cv.Content)}");
            Console.WriteLine();
        }
    }

    private string ExtractNameFromCv(string cvContent)
    {
        try
        {
            var lines = cvContent.Split('\n', '\r').Where(l => !string.IsNullOrWhiteSpace(l)).Take(20).ToList();

            foreach (var line in lines)
            {
                var cleanLine = line.Trim();
                if (cleanLine.Contains("Clément") || cleanLine.Contains("Tarin"))
                    return "Clément Tarin";
                if (cleanLine.ToLower().Contains("name:") || cleanLine.ToLower().Contains("nom:"))
                    return cleanLine.Split(':').Last().Trim();
            }

            // Première ligne non vide comme fallback
            var firstLine = lines.FirstOrDefault(l => l.Trim().Length > 5);
            return firstLine?.Trim() ?? "Nom non détecté";
        }
        catch
        {
            return "Nom non détecté";
        }
    }

    public List<Cv> GetCvs() => cvs;

    private string CleanFilePath(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return filePath;

        var cleaned = filePath.Trim()
            .Replace("\u202A", "")
            .Replace("\u200E", "")
            .Replace("\uFEFF", "")
            .Trim('"', '\'', ' ', '\t', '\r', '\n');

        if (cleaned.StartsWith("?C:"))
            cleaned = "C:" + cleaned.Substring(3);

        return cleaned;
    }

    private void SearchForCvFile()
    {
        try
        {
            var downloadsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(downloadsPath))
            {
                var files = Directory.GetFiles(downloadsPath, "*", SearchOption.TopDirectoryOnly)
                    .Where(f => f.ToLower().Contains("cv") || f.ToLower().Contains("resume") || f.ToLower().Contains("clement"))
                    .Take(5)
                    .ToList();

                if (files.Any())
                {
                    Console.WriteLine("\n📁 Fichiers potentiels dans Downloads:");
                    foreach (var file in files)
                    {
                        Console.WriteLine($"   📄 {file}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Erreur recherche: {ex.Message}");
        }
    }
}

public class JobApplicationManager
{
    private readonly Dictionary<string, int> clementSkills = new Dictionary<string, int>
    {
        // Technologies principales (score élevé)
        { "c#", 10 }, { ".net", 10 }, { ".net core", 10 }, { ".net 8", 10 }, { ".net framework", 8 },
        { "asp.net", 8 }, { "entity framework", 8 }, { "wpf", 7 }, { "wcf", 7 },
        
        // Cloud & DevOps
        { "azure", 9 }, { "aws", 8 }, { "docker", 8 }, { "kubernetes", 7 }, { "terraform", 7 },
        { "devops", 6 }, 
        
        // Frontend & Fullstack
        { "vue.js", 7 }, { "angular", 7 }, { "react", 7 }, { "javascript", 6 }, { "typescript", 6 },
        
        // Autres technologies
        { "java", 6 }, { "python", 6 }, { "sql", 6 }, { "sql server", 7 }, { "oracle", 5 },
        
        // Bases de données
        { "dynamodb", 5 }, { "mongodb", 5 }, { "postgresql", 5 },
        
        // Industries
        { "financial", 8 }, { "trading", 8 }, { "banking", 7 }, { "aeronautical", 8 },
        { "telecommunications", 7 }, { "scientific", 6 },
        
        // Méthodologies
        { "microservices", 7 }, { "scrum", 5 }, { "agile", 5 }, { "ci/cd", 5 }
    };

    public List<string> GetRecommendedSearches()
    {
        return new List<string>
        {
            "Developer", "Software Engineer", "IT", "Technology",
            "Senior Developer", "Full Stack", "Backend", "Frontend",
            "C#", ".NET", "Java", "Python", "JavaScript",
            "Cloud", "Azure", "AWS", "DevOps",
            "Valencia", "Spain", "Remote", "Madrid", "Barcelona"
        };
    }

    public void MatchCvToJob(Job job, List<Cv> cvs)
    {
        Console.WriteLine($"\n🎯 ANALYSE: {job.Title}");
        Console.WriteLine($"🏢 Entreprise: {job.Company}");
        Console.WriteLine($"📍 Localisation: {job.Location}");
        Console.WriteLine($"📊 Score de pertinence: {job.RelevanceScore}/50");
        Console.WriteLine($"🔗 URL: {job.Url}");

        if (!string.IsNullOrEmpty(job.ApplyUrl))
        {
            Console.WriteLine($"📝 Candidature disponible: OUI");
        }

        foreach (var cv in cvs)
        {
            var matchResult = CalculateDetailedMatchScore(job, cv);
            Console.WriteLine($"\n📄 CV: {cv.Name}");
            Console.WriteLine($"🤝 Score de matching: {matchResult.OverallScore}/100 - {matchResult.MatchLevel}");

            if (matchResult.MatchedSkills.Any())
            {
                Console.WriteLine("✅ Compétences correspondantes:");
                foreach (var skill in matchResult.MatchedSkills.OrderByDescending(s => s.Value).Take(5))
                {
                    Console.WriteLine($"   - {skill.Key}: +{skill.Value}");
                }
            }

            if (matchResult.MissingKeySkills.Any())
            {
                Console.WriteLine("❌ Compétences manquantes:");
                foreach (var skill in matchResult.MissingKeySkills.Take(3))
                {
                    Console.WriteLine($"   - {skill}");
                }
            }

            // Recommandation
            if (matchResult.OverallScore >= 60)
            {
                Console.WriteLine("🎉 EXCELLENTE OPPORTUNITÉ - Postulez!");
                if (!string.IsNullOrEmpty(job.ApplyUrl))
                {
                    Console.WriteLine("💡 URL Candidature directe disponible");
                }
            }
            else if (matchResult.OverallScore >= 40)
                Console.WriteLine("💡 BON MATCH - À considérer");
            else if (matchResult.OverallScore >= 20)
                Console.WriteLine("⚠️  MATCH MOYEN - À évaluer");
            else
                Console.WriteLine("🔍 PEU PERTINENT - Passer au suivant");
        }
    }

    public MatchResult CalculateDetailedMatchScore(Job job, Cv cv)
    {
        int score = 0;
        var jobText = $"{job.Title} {job.Description} {job.Company}".ToLower();
        var cvText = cv.Content.ToLower();
        var matchedSkills = new Dictionary<string, int>();
        var missingKeySkills = new List<string>();

        // Matching des compétences
        foreach (var skill in clementSkills)
        {
            if (jobText.Contains(skill.Key) && cvText.Contains(skill.Key))
            {
                score += skill.Value;
                matchedSkills[skill.Key] = skill.Value;
            }
            else if (jobText.Contains(skill.Key) && !cvText.Contains(skill.Key))
            {
                missingKeySkills.Add(skill.Key);
            }
        }

        // Bonus pour les postes seniors
        if (jobText.Contains("senior") && cvText.Contains("senior"))
            score += 10;

        // Bonus localisation
        if (!string.IsNullOrEmpty(job.Location))
        {
            if (job.Location.ToLower().Contains("valencia"))
                score += 15;
            else if (job.Location.ToLower().Contains("spain") || job.Location.ToLower().Contains("espagne"))
                score += 10;
            else if (job.Location.ToLower().Contains("remote") || job.Location.ToLower().Contains("télétravail"))
                score += 8;
        }

        // Bonus si le job a un score de pertinence élevé
        score += Math.Min(job.RelevanceScore, 20);

        score = Math.Min(score, 100);

        return new MatchResult
        {
            OverallScore = score,
            MatchedSkills = matchedSkills,
            MissingKeySkills = missingKeySkills,
            MatchLevel = GetMatchLevel(score)
        };
    }

    private string GetMatchLevel(int score)
    {
        return score switch
        {
            >= 80 => "EXCELLENT",
            >= 60 => "TRÈS BON",
            >= 40 => "BON",
            >= 20 => "MOYEN",
            _ => "FAIBLE"
        };
    }

    public class MatchResult
    {
        public int OverallScore { get; set; }
        public Dictionary<string, int> MatchedSkills { get; set; }
        public List<string> MissingKeySkills { get; set; }
        public string MatchLevel { get; set; }
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        var cvManager = new CvManager();
        var jobApplicationManager = new JobApplicationManager();
        var linkedInScraper = new LinkedInJobScraper();

        Console.WriteLine("=== 🤖 ASSISTANT RECHERCHE EMPLOI UNIVERSEL ===");
        Console.WriteLine("🎯 Technologies: .NET, Java, Python, Cloud, DevOps, Full Stack\n");

        var recommendedSearches = jobApplicationManager.GetRecommendedSearches();
        Console.WriteLine("🔍 CRITÈRES DE RECHERCHE ÉLARGIS:");
        Console.WriteLine("   • Développeurs & Ingénieurs IT");
        Console.WriteLine("   • Technologies: .NET, Java, Python, JavaScript, Cloud");
        Console.WriteLine("   • Postes: Senior, Full Stack, Backend, Frontend, DevOps");
        Console.WriteLine("   • Localisations: Espagne, Remote, Valencia\n");

        bool running = true;
        while (running)
        {
            Console.WriteLine(new string('═', 60));
            Console.WriteLine("📋 MENU PRINCIPAL:");
            Console.WriteLine("1. 🔍 Recherche large emplois IT/Dev");
            Console.WriteLine("2. 🎯 Analyser un job spécifique (URL)");
            Console.WriteLine("3. 📁 Ajouter un CV");
            Console.WriteLine("4. 📋 Lister les CVs");
            Console.WriteLine("5. 🤝 Matching avec emplois trouvés");
            Console.WriteLine("6. 🚪 Quitter");
            Console.Write("👉 Votre choix: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await SearchITJobsBroad(linkedInScraper, jobApplicationManager);
                    break;
                case "2":
                    await FetchSpecificJob(linkedInScraper);
                    break;
                case "3":
                    AddCvInteractive(cvManager);
                    break;
                case "4":
                    cvManager.ListCvs();
                    break;
                case "5":
                    await MatchCvsToITJobs(cvManager, jobApplicationManager, linkedInScraper);
                    break;
                case "6":
                    running = false;
                    break;
                default:
                    Console.WriteLine("❌ Option invalide.");
                    break;
            }
        }

        linkedInScraper.Dispose();
        Console.WriteLine("👋 Merci d'avoir utilisé l'assistant recherche d'emploi!");
    }

    static async Task SearchITJobsBroad(LinkedInJobScraper scraper, JobApplicationManager jobManager)
    {
        Console.WriteLine("\n🎯 LANCEMENT RECHERCHES ÉLARGIES IT/DEV...");

        var searches = new[]
        {
            "Developer Spain", "Software Engineer Valencia", "IT Remote",
            "Senior Developer Spain", "Full Stack Developer", "Backend Engineer",
            "C# Developer", ".NET Spain", "Java Developer", "Python Developer",
            "Cloud Engineer", "Azure Spain", "DevOps Engineer"
        };

        var allJobs = new List<Job>();
        int totalFound = 0;

        foreach (var search in searches.Take(8)) // Limiter le nombre de recherches
        {
            Console.WriteLine($"\n🔍 Recherche: '{search}'");
            try
            {
                var jobs = await scraper.SearchJobsAsync(search, "", 20); // Pas de localisation spécifique pour plus de résultats
                totalFound += jobs.Count;
                allJobs.AddRange(jobs);

                // Afficher les 2 meilleurs résultats de cette recherche
                var topJobs = jobs.OrderByDescending(j => j.RelevanceScore).Take(2).ToList();
                foreach (var job in topJobs)
                {
                    Console.WriteLine($"   ✅ {job.Title} - {job.Company} (Score: {job.RelevanceScore})");
                }

                if (!jobs.Any())
                {
                    Console.WriteLine("   ⚠️  Aucun job pertinent trouvé avec ces critères");
                }

                await Task.Delay(2500); // Pause importante entre les recherches
            }
            catch (Exception ex)
            {
                Console.WriteLine($"   ❌ Erreur: {ex.Message}");
            }
        }

        // Consolider les résultats
        var uniqueJobs = allJobs
            .GroupBy(j => j.Url)
            .Select(g => g.OrderByDescending(j => j.RelevanceScore).First())
            .Where(j => j.RelevanceScore > 0) // Seulement les jobs pertinents
            .OrderByDescending(j => j.RelevanceScore)
            .Take(20)
            .ToList();

        Console.WriteLine($"\n📊 RÉSULTATS FINAUX:");
        Console.WriteLine($"   • Total brut: {totalFound} jobs");
        Console.WriteLine($"   • Après filtrage: {uniqueJobs.Count} jobs pertinents");
        Console.WriteLine($"   • Meilleur score: {(uniqueJobs.FirstOrDefault()?.RelevanceScore ?? 0)}/50");

        if (uniqueJobs.Any())
        {
            Console.WriteLine("\n🎪 TOP OPPORTUNITÉS TROUVÉES:");
            for (int i = 0; i < Math.Min(uniqueJobs.Count, 10); i++)
            {
                var job = uniqueJobs[i];
                Console.WriteLine($"   {i + 1}. [{job.RelevanceScore}/50] {job.Title}");
                Console.WriteLine($"      🏢 {job.Company} | 📍 {job.Location}");
                Console.WriteLine($"      🔗 {job.Url}");
                if (!string.IsNullOrEmpty(job.ApplyUrl))
                {
                    Console.WriteLine($"      📝 CANDIDATURE DIRECTE DISPONIBLE");
                }
                Console.WriteLine();
            }

            // Sauvegarder les résultats pour le matching
            await SaveJobsForMatching(uniqueJobs);
        }
        else
        {
            Console.WriteLine("\n❌ Aucun job pertinent trouvé. Suggestions:");
            Console.WriteLine("   • Vérifiez votre connexion Internet");
            Console.WriteLine("   • Essayez des termes de recherche plus génériques");
            Console.WriteLine("   • Réessayez plus tard (LinkedIn peut limiter les requêtes)");
        }
    }

    static async Task MatchCvsToITJobs(CvManager cvManager, JobApplicationManager jobApplicationManager, LinkedInJobScraper scraper)
    {
        var cvs = cvManager.GetCvs();
        if (cvs.Count == 0)
        {
            Console.WriteLine("❌ Aucun CV disponible. Ajoutez d'abord un CV (option 3).");
            return;
        }

        Console.WriteLine("\n🤝 LANCEMENT DU MATCHING AVEC LES JOBS TROUVÉS...");

        // Charger les jobs sauvegardés
        var savedJobs = await LoadJobsForMatching();

        if (!savedJobs.Any())
        {
            Console.WriteLine("❌ Aucun job sauvegardé. Lancez d'abord une recherche (option 1).");
            return;
        }

        Console.WriteLine($"📊 Analyse de {savedJobs.Count} jobs sauvegardés...\n");

        int analyzedCount = 0;
        foreach (var job in savedJobs.Take(8)) // Limiter l'analyse
        {
            jobApplicationManager.MatchCvToJob(job, cvs);
            Console.WriteLine(new string('─', 60));
            analyzedCount++;

            if (analyzedCount < savedJobs.Count)
            {
                await Task.Delay(1000); // Pause entre les analyses
            }
        }

        Console.WriteLine($"\n✅ Analyse terminée: {analyzedCount} jobs évalués");
    }

    static async Task SaveJobsForMatching(List<Job> jobs)
    {
        try
        {
            var tempFile = "jobs_temp.txt";
            var lines = jobs.Select(j => $"{j.Title}|{j.Company}|{j.Location}|{j.Url}|{j.ApplyUrl}|{j.RelevanceScore}");
            await File.WriteAllLinesAsync(tempFile, lines);
            Console.WriteLine($"💾 {jobs.Count} jobs sauvegardés pour le matching");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Erreur sauvegarde jobs: {ex.Message}");
        }
    }

    static async Task<List<Job>> LoadJobsForMatching()
    {
        var jobs = new List<Job>();
        try
        {
            var tempFile = "jobs_temp.txt";
            if (File.Exists(tempFile))
            {
                var lines = await File.ReadAllLinesAsync(tempFile);
                foreach (var line in lines)
                {
                    var parts = line.Split('|');
                    if (parts.Length >= 5)
                    {
                        jobs.Add(new Job
                        {
                            Title = parts[0],
                            Company = parts[1],
                            Location = parts[2],
                            Url = parts[3],
                            ApplyUrl = parts.Length > 4 ? parts[4] : null,
                            RelevanceScore = parts.Length > 5 && int.TryParse(parts[5], out int score) ? score : 0
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Erreur chargement jobs: {ex.Message}");
        }
        return jobs;
    }

    static async Task FetchSpecificJob(LinkedInJobScraper scraper)
    {
        Console.Write("🔗 Entrez l'URL LinkedIn du job: ");
        var jobUrl = Console.ReadLine();

        if (!string.IsNullOrEmpty(jobUrl) && jobUrl.Contains("linkedin.com"))
        {
            try
            {
                var htmlContent = await scraper.FetchJobPageAsync(jobUrl);
                if (!string.IsNullOrEmpty(htmlContent))
                {
                    var job = scraper.ParseJobDetails(htmlContent, jobUrl);
                    job.RelevanceScore = new LinkedInJobScraper().CalculateJobRelevance(job); // Méthode fictive, à adapter
                    DisplayJobDetails(job);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erreur: {ex.Message}");
            }
        }
        else
        {
            Console.WriteLine("❌ URL LinkedIn invalide.");
        }
    }

    static void DisplayJobDetails(Job job)
    {
        Console.WriteLine("\n📋 DÉTAILS DU JOB:");
        Console.WriteLine($"   🎯 Titre: {job.Title}");
        Console.WriteLine($"   🏢 Entreprise: {job.Company}");
        Console.WriteLine($"   📍 Localisation: {job.Location}");
        Console.WriteLine($"   📊 Score de pertinence: {job.RelevanceScore}/50");
        Console.WriteLine($"   🔗 URL: {job.Url}");
        if (!string.IsNullOrEmpty(job.ApplyUrl))
        {
            Console.WriteLine($"   📝 URL Candidature: {job.ApplyUrl}");
        }
        if (!string.IsNullOrEmpty(job.Description))
        {
            var preview = job.Description.Length > 250 ? job.Description.Substring(0, 250) + "..." : job.Description;
            Console.WriteLine($"   📝 Description: {preview}");
        }
    }

    static void AddCvInteractive(CvManager cvManager)
    {
        Console.WriteLine("\n📁 AJOUTER UN CV:");
        Console.WriteLine("1. 🔍 Recherche automatique");
        Console.WriteLine("2. ⌨️  Chemin manuel");
        Console.Write("👉 Choix: ");

        var method = Console.ReadLine();
        if (method == "1")
            cvManager.AddCvInteractive();
        else
        {
            Console.Write("📁 Entrez le chemin complet: ");
            var path = Console.ReadLine();
            if (!string.IsNullOrEmpty(path))
            {
                cvManager.AddCv(path);
            }
        }
    }
}
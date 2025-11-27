# LinkedIn Job Scraper & CV Matcher

A comprehensive C# application for automated job searching on LinkedIn with intelligent CV matching and relevance scoring.

## 🌟 Features

### 🔍 Smart Job Search
- **Multi-criteria search** across LinkedIn job listings
- **Relevance scoring** based on technologies, experience levels, and job types
- **Location filtering** with support for remote positions
- **Experience level targeting** (Mid, Senior, Director)

### 📊 Intelligent Matching
- **CV-to-job matching algorithm** with detailed scoring
- **Skill-based analysis** with weighted importance
- **Location preference scoring** (Valencia, Spain, Remote)
- **Experience level matching**

### 📁 CV Management
- **Interactive CV discovery** across common folders
- **Multiple format support** (PDF, DOC, DOCX, TXT)
- **Automatic name extraction** from CV content
- **Batch CV processing**

### 🎯 Targeted Search Profiles
- **Technology focus**: .NET, C#, Java, Python, Cloud, DevOps
- **Industry preferences**: Financial, Trading, Banking, Aeronautical
- **Position types**: Developer, Software Engineer, Full Stack, Backend

## 🚀 Quick Start

### Prerequisites
- .NET Framework 4.7.2 or later
- Internet connection for LinkedIn access
- CV files in common formats (PDF, DOC, DOCX, TXT)

### Basic Usage

1. **Add your CV**
   ```
   Choose option 3 from the main menu
   Select automatic search or manual path entry
   ```

2. **Search for jobs**
   ```
   Choose option 1 for broad IT/Developer job search
   The system will search across multiple criteria automatically
   ```

3. **Analyze matches**
   ```
   Choose option 5 to match your CV against found jobs
   Get detailed compatibility scores and recommendations
   ```

## 🔧 Core Components

### LinkedInJobScraper
- Handles HTTP requests to LinkedIn
- Parses job listings and details
- Implements relevance scoring
- Manages request rate limiting

### CvManager
- File discovery and loading
- Content extraction and processing
- Multiple CV storage and management

### JobApplicationManager
- Skill matching algorithm
- Location preference scoring
- Match result analysis and recommendations

## 📈 Relevance Scoring

The system evaluates jobs based on:

### Primary Technologies (High Score)
- `.NET`, `C#`, `ASP.NET`, `Entity Framework` (+10 each)

### Secondary Technologies
- `Java`, `Python`, `JavaScript`, `Azure`, `AWS` (+5 each)

### Position Types
- `Developer`, `Engineer`, `Software` (+3 each)

### Experience Levels
- `Senior`, `Lead`, `Architect` (+4 each)

### Stack Types
- `Full Stack`, `Backend`, `Frontend` (+3 each)

## 🎪 Search Strategies

The application performs broad searches across:

- **Technology stacks**: .NET, Java, Python, JavaScript
- **Position types**: Developer, Engineer, Full Stack, Backend
- **Locations**: Spain, Remote, Valencia, Madrid, Barcelona
- **Experience levels**: Senior, Mid-level

## 📊 Matching Algorithm

### Skill Matching (0-100 points)
- **Technical skills**: Weighted by importance
- **Industry experience**: Financial, Trading, Aeronautical
- **Location preferences**: Valencia bonus, Spain bonus, Remote bonus
- **Seniority matching**: Experience level alignment

### Recommendation Levels
- **80+**: EXCELLENT - Strong recommendation
- **60-79**: TRÈS BON - Good match
- **40-59**: BON - Consider applying
- **20-39**: MOYEN - Evaluate carefully
- **<20**: FAIBLE - Low relevance

## ⚙️ Configuration

### Search Parameters
- Default limit: 25 jobs per search
- Time filter: Last 30 days
- Remote work preference
- Mid to Director experience levels

### Rate Limiting
- 2-second delays between detailed job fetches
- 2.5-second delays between search queries
- Built-in error handling for request limits

## 🛠️ Technical Details

### Supported Platforms
- Windows (primary)
- Cross-platform with .NET Core

### Dependencies
- `System.Net.Http` for web requests
- `System.Text.RegularExpressions` for HTML parsing
- `System.Web` for URL encoding

### File Handling
- Maximum file size: 10MB
- Supported encodings: UTF-8, ANSI
- Automatic file path cleaning

## 🔒 Privacy & Compliance

- Uses LinkedIn's public job API
- No authentication required for job search
- Respects rate limiting to avoid blocking
- Local CV processing (no external sharing)

## 📝 Usage Tips

1. **Start with broad searches** to build job database
2. **Add multiple CVs** for different role types
3. **Focus on high-score matches** (>60) for best results
4. **Use direct apply URLs** when available for quick applications
5. **Regularly update searches** for fresh opportunities

## 🐛 Troubleshooting

### Common Issues
- **No jobs found**: Check internet connection, try broader search terms
- **CV not loading**: Verify file path, check file size and format
- **Low match scores**: Consider updating CV with missing skills

### Performance Notes
- Initial search may take 2-3 minutes
- Detailed matching provides best results after multiple searches
- System improves with more CV content and search history

---

**Note**: This tool is designed for legitimate job searching and respects LinkedIn's terms of service. Use responsibly and considerately.

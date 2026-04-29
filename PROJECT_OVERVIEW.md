# ResuMatch AI - Project Overview

ResuMatch AI is an intelligent job application assistant that helps users tailor their professional documents (resumes and cover letters) to specific job descriptions using AI.

## 🚀 Core Idea
The application allows users to:
1. **Manage a Master Profile**: Store education, work experience, and skills in a centralized location.
2. **AI-Powered Tailoring**: Paste a job description and generate a resume and cover letter specifically optimized for that role.
3. **Application Tracking**: Record every application, track its progress (Applied, Interviewing, etc.), and view pipeline analytics.
4. **Document Repository**: Access a master list of all applied jobs and redownload tailored documents at any time.

---

## 🏗️ System Architecture

The project follows a modern decoupled architecture:

### **Backend: ASP.NET Core (C#)**
- **Clean Architecture**: Organized into Domain, Application, Infrastructure, and API layers.
- **Persistence**: Entity Framework Core with a relational database.
- **Security**: JWT-based authentication with BCrypt password hashing.
- **AI Integration**: Custom agents interacting with LLM APIs for document generation.

### **Frontend: React + TypeScript**
- **Vite**: Build tool for fast development.
- **Styling**: Tailwind CSS + shadcn/ui for a premium, modern aesthetic.
- **State Management**: React Context for Auth and local state for forms.
- **Visualizations**: Recharts for application pipeline analytics (Sankey charts).

---

## 🔐 API Documentation

### **1. Authentication (`/api/auth`)**
| Endpoint | Method | Description |
| :--- | :--- | :--- |
| `/register` | `POST` | Registers a new user and returns a JWT. |
| `/login` | `POST` | Validates credentials and returns a JWT. |

**Example Request (Login/Register):**
```json
{
  "email": "user@example.com",
  "password": "securepassword123"
}
```

**Example Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

---

### **2. User Profile (`/api/profile`)**
Requires `Authorization: Bearer <token>`

| Endpoint | Method | Description |
| :--- | :--- | :--- |
| `/` | `GET` | Fetches the full user profile (Education, Work, Skills). |
| `/summary` | `PUT` | Updates the professional summary. |
| `/skills` | `PUT` | Updates the skills list. |
| `/experiences` | `POST` | Adds a new work experience entry. |
| `/education` | `POST` | Adds a new education entry. |

**Example Profile Object (GET /api/profile):**
```json
{
  "id": "guid",
  "summary": "Experienced Software Engineer...",
  "skills": ["React", "C#", "AI"],
  "workExperiences": [
    {
      "id": "guid",
      "jobTitle": "Senior Developer",
      "companyName": "Tech Corp",
      "bulletPoints": ["Led a team of 5...", "Reduced latency by 20%"],
      "startMonth": 1,
      "startYear": 2020,
      "isCurrent": true
    }
  ],
  "educations": [
    {
      "id": "guid",
      "programmeName": "BSc Computer Science",
      "institutionName": "University of Tech",
      "startYear": 2016,
      "endYear": 2019
    }
  ]
}
```

---

### **3. Job Applications (`/api/applications`)**
Requires `Authorization: Bearer <token>`

| Endpoint | Method | Description |
| :--- | :--- | :--- |
| `/` | `GET` | Returns a list of all job applications (Master List). |
| `/` | `POST` | Creates a new application record (Status: Pending). |
| `/{id}/generate` | `POST` | Triggers AI generation for resume and cover letter. |

**Create Application Request (POST /api/applications):**
```json
{
  "jobDescription": "Full job description text here...",
  "jobTitle": "Software Engineer",
  "companyName": "Google"
}
```

**Generation Response (POST /api/applications/{id}/generate):**
```json
{
  "resume": "Optimized resume content in Markdown/JSON format...",
  "coverLetter": "Dear Hiring Manager, I am excited to apply..."
}
```

---

## 🤖 AI Agent Logic

The application uses two specialized agents:

1. **ResumeAgent**:
   - **Input**: User Profile + Job Description.
   - **Logic**: Analyzes keywords in the JD and rewrites profile bullet points to highlight relevant achievements without inventing fake experience.
   - **Output**: A tailored JSON structure containing a summary and optimized experience blocks.

2. **CoverLetterAgent**:
   - **Input**: Tailored Resume + Job Description.
   - **Logic**: Connects the candidate's specific tailored achievements to the company's needs described in the JD.
   - **Output**: A professional, persuasive cover letter.

---

## 📊 Analytics & Tracking

- **Status Workflow**: Applications move through stages: `Pending` -> `Completed` -> `Applied` -> `Interviewing` -> `Offer`.
- **Pipeline Visualization**: The "Analytics" section uses a Sankey diagram to show the conversion rate from initial applications to offers, helping users identify where their funnel is weakest.
- **Persistence**: All generated documents are saved in the database, allowing users to revisit any past application and redownload their tailored files.

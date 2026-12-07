# Mistake Vault

**Mistake Vault** is a fullstack study web application for students built with **Blazor Web App (.NET 10, Interactive Server)**, **Tailwind CSS v4**, and **Supabase (PostgreSQL + Storage)**.

Instead of looking at a graded quiz or exam and moving on, students log the questions they missed, classify *why* they missed them, review them on a spaced-repetition schedule, trace recurring weaknesses back to shared prerequisite root causes, and build risk-ranked pre-exam study sessions.

---

## Live Demo & Hosting Notice

* **Live URL:** `https://mistakevault-r4dv.onrender.com` 

> **Render Free Tier Inactivity Notice:**  
> This application is hosted on Render's **Free** tier. After ~15 minutes of inactivity, the server automatically spins down to sleep. **The first visit after inactivity may take 30–60 seconds to wake up.** If the page initially appears slow or shows a reconnection prompt while waking up, please wait a moment and refresh once—afterward, navigation and real-time SignalR updates run normally.

---

## Core Features

* **Today's Review (`/`, `/review`):** Displays only the mistake cards due today or overdue using a fixed spaced-repetition ladder (**1 day → 3 days → 7 days → 14 days → Mastered**). Getting a card right extends the interval; getting it wrong resets it to tomorrow.
* **Quick Mistake Logging (`+ Add Mistake` & `/mistakes`):** Fast logging modal with Course, Topic, Error Type (`Careless`, `Didn't Understand`, `Misread Question`, `Ran Out of Time`), Question, Answer, plus optional Source (`Quiz`, `Homework`, `Exam`, `Practice Test`), Personal Note, and Question Photo upload (stored in Supabase Storage).
* **Dashboard (`/dashboard`):** Visualizes error-type percentages, highest-point-loss topics, weak-spot mastery meters, and automated study insights, filterable by Course and Date Range.
* **Concept Map & Root-Cause Detection (`/map`):** Interactive SVG prerequisite graph per course. Traces unresolved mistakes backward through prerequisite links to highlight the shared **Root Cause** topic to review first.
* **Exam Mode (`/exam`):** Select the topics covered on an upcoming exam to rank them by Risk Score:
  $$\text{Risk} = (100 - \text{Mastery}) + \min(20,\; 4 \times \text{Failed Reviews}) + \min(15,\; 5 \times \text{Shaky Prerequisites})$$
  Includes a focused practice drill mode (logs practice accuracy without skipping spaced-repetition stages).
* **Profile & Lifetime Records (`/profile`):** Profile editing with avatar upload (Supabase Storage), active courses summary, current and longest daily review streaks, mastered mistake count, and Most Improved Course/Topic calculations.

---

## How to Use the Application

1. **Create an Account (`/signup`) or Log In (`/login`):**
   * Register with a username, nickname, phone number, email, year level/program, and password (minimum 8 characters).
2. **Set Up a Course & Prerequisite Map (`/map`):**
   * Add a course (e.g., *Calculus I* or *Computer Programming 2*), add its topics, and link what each topic requires first (e.g., *Chain Rule* requires *Derivatives*).
3. **Log Mistakes (`+ Add Mistake` in the sidebar or `/mistakes`):**
   * After getting a quiz, homework, or exam back, click **`+ Add Mistake`**.
   * Pick the course, topic, and error type, then enter the question, correct answer, and optional note/photo.
   * Newly logged mistakes are automatically scheduled to enter **Today's Review** starting **tomorrow**.
4. **Complete Daily Reviews (`/`):**
   * Open **Today's Review** each day, solve the prompt on your own, click **Flip card**, and honestly grade yourself (**Got it right** / **Got it wrong**).
5. **Analyze Patterns (`/dashboard` & `/map`):**
   * Use **Dashboard** to check whether most of your lost points come from careless slips, misread questions, time pressure, or conceptual gaps.
   * Check **Concept Map** whenever multiple topics struggle at once to see the shared root prerequisite.
6. **Prepare Before Exams (`/exam`):**
   * Select your exam's course and check the topics on the test to generate a risk-ordered study queue, then click **Start study session**.
7. **Track Progress (`/profile`):**
   * View your daily review streak, total mastered cards, and update your profile details or avatar.

**If you want to see directly there is a dummy account username: alexander, password: 12345678**

---

## Tech Stack & Project Structure

* **Frontend / Server:** ASP.NET Core Blazor Web App (`.NET 10`, Interactive Server / SignalR)
* **Styling:** Tailwind CSS v4 CLI + custom component styles (`Styles/app.css` → `wwwroot/css/app.css`)
* **Database & File Storage:** Supabase (PostgreSQL via `Supabase.Client` / PostgREST + Supabase Storage buckets `profiles` & `mistakes`)
* **Hosting:** Docker on Render

```text
MistakeVault/                       # Repository root
├── MistakeVault/                   # Blazor Interactive Server project
│   ├── Components/
│   │   ├── Layout/                 # MainLayout, AuthLayout, ReconnectModal
│   │   ├── Pages/                  # Review, Dashboard, Mistakes, ConceptMap, Exam, Profile, Login, SignUp, Error, NotFound
│   │   ├── Shared/                 # MistakeModal, ReviewCard, BarList, Avatar
│   │   ├── _Imports.razor
│   │   ├── App.razor
│   │   ├── DataPage.cs
│   │   └── Routes.razor
│   ├── Models/
│   │   ├── Entities/               # User, Course, Topic, TopicPrerequisite, Mistake, ReviewLog
│   │   ├── Enums/                  # ErrorType, MistakeSource
│   │   └── Extensions/             # Clock, ModelLabelExtensions
│   ├── Properties/
│   │   └── launchSettings.json
│   ├── Services/                   # AuthState, VaultService, SupabaseVaultRepository, SupabaseStorageService, Analytics, SpacedRepetition, Passwords, UiState, Fmt, IVaultRepository
│   ├── Styles/
│   │   └── app.css                 # Tailwind CSS v4 source file
│   ├── wwwroot/
│   │   ├── css/app.css             # Compiled & minified CSS served by the app
│   │   ├── images/application/     # Logos & auth illustrations
│   │   └── favicon.png
│   ├── .gitignore
│   ├── appsettings.json
│   ├── MistakeVault.csproj
│   ├── package.json
│   └── Program.cs                  # (Add Dockerfile here when deploying to Render)
└── README.md
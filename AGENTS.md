# AGENTS.md — Clinic Management System

## 1. Agent Control & Workflow Rules (CRITICAL)

- **One Phase / One Sub-Task at a Time:** Never implement multiple phases or sub-tasks in one turn. Complete only the single phase or sub-task requested, then **STOP**, report changes, and ask permission before moving to the next step.
- **Keep Changes Small & Testable:** Touch only the files required for the active sub-task so every step is easy to review, run, and debug.
- **Explain & Verify Before Moving On:** After every sub-task, list:
  1. **Files Created** (exact path + purpose)
  2. **Files Modified** (exact path + what changed and why)
  3. **How It Works** (clear, simple explanation of the code, data flow, and UI/JS logic)
  4. **How to Test / Verify** (exact URL, UI action, or MongoDB Compass / `mongosh` check)
- **Solo Developer + Agent Mode:** Assume I am building this solo with you over a 2-week timeline. Keep explanations clear, practical, and easy to maintain.
- **Database First & Safe Data Handling:** Do NOT drop existing collections or overwrite user data unexpectedly. Map C# models cleanly to the 8 MongoDB collections in `ClinicManagementDb`.
- **Business Logic Rules:**
  - Unknown patient blood types must default to and be stored as `"Unknown"`.
  - Medicine items must link to `medicine_categories` (`CategoryId`).
  - Invoice totals (`ConsultationFee + MedicineTotal - Discount = GrandTotal`) must be auto-calculated consistently.
- **No Unrequested Scope:** Keep changes strictly inside the requested task.

---

## 2. Tech Stack & Environment

- **Framework:** ASP.NET Core MVC (C#, Razor Views `.cshtml`)
- **Frontend:** Razor Views, HTML, CSS (`wwwroot/css/`), JavaScript (`wwwroot/js/`), Tabler-inspired clean admin UI, Bootstrap Icons (`bi bi-*`)
- **Architecture:** MVC + Service Layer (`Controllers` -> `Services` -> `MongoDbService` -> `Local MongoDB`)
- **Database:** Local MongoDB (`mongodb://localhost:27017`, Database: `ClinicManagementDb`)
- **NuGet Package:** `MongoDB.Driver` (installed)
- **DB Inspection Tool:** MongoDB Compass / `mongosh`

---

## 3. Database Schema Structure (8 MongoDB Collections)

### A. Staff & Authentication

1. **`users`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `FullName` (string)
   - `Username` / `Email` (string, unique)
   - `PasswordHash` (string)
   - `Role` (string: `"Admin"`, `"Doctor"`, `"Receptionist"`, `"Cashier"`)
   - `IsActive` (bool, default `true`)
   - `CreatedAt` (DateTime)

### B. Patients, Doctors & Appointments

2. **`patients`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `FullName` (string)
   - `Gender` (string)
   - `Age` (int)
   - `Phone` (string)
   - `BloodType` (string, default `"Unknown"`)
   - `Address` (string)
   - `Allergies` (`List<string>`)
   - `CreatedAt` (DateTime)
3. **`doctors`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `FullName` (string)
   - `Specialization` (string)
   - `Phone` (string)
   - `ConsultationFee` (decimal)
   - `IsAvailable` (bool, default `true`)
4. **`appointments`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `PatientId` (string, references `patients.Id`)
   - `DoctorId` (string, references `doctors.Id`)
   - `AppointmentDate` (DateTime)
   - `Reason` (string)
   - `Status` (string: `"Scheduled"`, `"Completed"`, `"Cancelled"`)
   - `CreatedAt` (DateTime)

### C. Pharmacy Inventory & Categories

5. **`medicine_categories`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `Name` (string, unique)
   - `Description` (string)
   - `IsActive` (bool, default `true`)
6. **`medicines`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `CategoryId` (string, references `medicine_categories.Id`)
   - `Name` (string)
   - `UnitPrice` (decimal)
   - `StockQuantity` (int)
   - `ReorderLevel` (int, default `10`)
   - `ExpiryDate` (DateTime, nullable)

### D. Consultations & Billing

7. **`medical_records`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `PatientId` (string, references `patients.Id`)
   - `DoctorId` (string, references `doctors.Id`)
   - `AppointmentId` (string, references `appointments.Id`)
   - `Symptoms` (string)
   - `Diagnosis` (string)
   - `Notes` (string)
   - `Prescriptions` (`List<PrescriptionItem>`: `MedicineId`, `MedicineName`, `Dosage`, `Quantity`, `UnitPrice`, `Subtotal`)
   - `CreatedAt` (DateTime)
8. **`invoices`**
   - `Id` (`[BsonId]`, `[BsonRepresentation(BsonType.ObjectId)]`, string)
   - `PatientId` (string, references `patients.Id`)
   - `AppointmentId` (string, references `appointments.Id`)
   - `MedicalRecordId` (string, nullable, references `medical_records.Id`)
   - `ConsultationFee` (decimal)
   - `MedicineTotal` (decimal)
   - `Discount` (decimal, default `0`)
   - `GrandTotal` (decimal: `ConsultationFee + MedicineTotal - Discount`)
   - `Status` (string: `"Unpaid"`, `"Paid"`, `"Cancelled"`)
   - `PaidAt` (DateTime, nullable)
   - `CreatedAt` (DateTime)

---

## 4. End-to-End UI Navigation Flow

- **Login (`/Auth/Login`) & Logout (`/Auth/Logout`)** -> Authenticates staff from `users`, sets session/cookie identity & role (`Admin`, `Doctor`, `Receptionist`, `Cashier`), redirects to `/`.
- **Dashboard (`/`)** -> Summary cards (Total Patients, Today's Appointments, Low-Stock Medicines, Unpaid Invoices) + quick actions and recent activity.
- **Patients (`/Patient`)** -> List (with live JS search by name/phone), Create, Edit, Details; defaults `BloodType` to `"Unknown"`.
- **Doctors (`/Doctor`)** -> List, Create, Edit, toggle availability, set `ConsultationFee`.
- **Appointments (`/Appointment`)** -> List, Create (select Patient + Doctor), update status (`Scheduled`, `Completed`, `Cancelled`) with JS confirmation.
- **Medicine Categories (`/MedicineCategory`)** -> List, Create, Edit, toggle active status.
- **Medicines (`/Medicine`)** -> List (filter by category + low-stock badge when `StockQuantity <= ReorderLevel`), Create, Edit, restock.
- **Medical Records (`/MedicalRecord`)** -> Create/View consultation linked to Patient, Doctor, and Appointment; JS dynamic prescription rows (`+ Add Medicine` / remove row) with live subtotal calculation.
- **Invoices (`/Invoice`)** -> List, Create/View invoice linked to consultation/appointment; JS auto-calculation of `ConsultationFee + MedicineTotal - Discount = GrandTotal`; Mark as Paid + printable receipt view (`window.print()`).

---

## 5. UI & Razor View Design Guidelines (Tabler-Style + Bootstrap Icons)

- **Visual Style (No Default/Traditional Bootstrap Look):** Design all pages with a Tabler-inspired modern admin dashboard style:
  - Soft off-white/slate page canvas (e.g., `#f6f8fb`), crisp white cards (`#ffffff`) with subtle `1px solid #e6e7e9` borders and minimal shadows.
  - Clean typography with generous padding, clear page headers (`page-pretitle` + `page-title` + right-aligned primary action button).
  - Refined muted color palette with subtle tinted status badges (soft background + darker text) for `Scheduled`, `Completed`, `Cancelled`, `Unpaid`, `Paid`, and `Low Stock`.
- **Icons:** Use **Bootstrap Icons** (`<i class="bi bi-..."></i>`) consistently across the sidebar, buttons, KPI cards, and table actions. Do not use emojis or mixed icon libraries.
- **Consistent Layout (`Views/Shared/_Layout.cshtml`):**
  - Clean vertical sidebar with grouped sections (`Overview`, `Front Desk`, `Pharmacy`, `Billing`), active route highlighting, and a minimal top bar showing the logged-in user/role.
  - Include `@media print` rules so `/Invoice/Details/{id}` prints cleanly without the sidebar, top bar, or buttons.
- **Tables, Forms & Empty States:**
  - Put tables inside cards with `table-responsive`, subtle hover states, uppercase muted headers, right-aligned numbers/prices/quantities, and left-aligned text.
  - Include `asp-validation-for`, `asp-validation-summary`, `TempData` alert banners (`_Alerts.cshtml`), sensible defaults (`BloodType = "Unknown"`), double-submit protection, and clean empty-state cards when a list has no records yet.
- **One View / One UI Polish Task at a Time:** Scope UI edits to one controller/view group per sub-task.

---

## 6. Two-Week Build Phases (End-to-End)

**Status legend:** `[x]` done · `[~]` partially done / in progress · `[ ]` not started

### Week 1: Setup, Auth, Core Records & Appointments

- **Phase 1: Database Connection & C# Models (Days 1–2)**
  - `[~]` **Task 1.1:** Configure `appsettings.json` (`mongodb://localhost:27017`, `ClinicManagementDb`), `MongoDbService.cs`, and `Program.cs` registration.
  - `[ ]` **Task 1.2:** Create C# model classes in `Models/` for all 8 collections (`User`, `Patient`, `Doctor`, `Appointment`, `MedicineCategory`, `Medicine`, `MedicalRecord`, `Invoice` + embedded prescription item).
  - `[ ]` **Task 1.3:** Create `DbSeeder.cs` to seed initial staff users, medicine categories, and sample clinic records when empty, then verify in MongoDB Compass.

- **Phase 2: Shared Layout & Staff Authentication (Days 3–4)**
  - `[ ]` **Task 2.1:** Build `Views/Shared/_Layout.cshtml` (Tabler style + Bootstrap Icons) and `_Alerts.cshtml` with clean navigation, active link state, and print styles.
  - `[ ]` **Task 2.2:** Build `AuthController` + `Login.cshtml` / `Logout` using `users` and role awareness (`Admin`, `Doctor`, `Receptionist`, `Cashier`).

- **Phase 3: Patients & Doctors CRUD (Day 5)**
  - `[ ]` **Task 3.1:** Build `PatientController` + Views (`Index`, `Create`, `Edit`, `Details`) with `"Unknown"` default blood type and `wwwroot/js/patient-search.js` live search.
  - `[ ]` **Task 3.2:** Build `DoctorController` + Views (`Index`, `Create`, `Edit`) with `ConsultationFee` and availability status.

- **Phase 4: Appointments Workflow (Days 6–7)**
  - `[ ]` **Task 4.1:** Build `AppointmentController` + Views (`Index`, `Create`, `Edit`) linking `patients` and `doctors`.
  - `[ ]` **Task 4.2:** Add status updates (`Scheduled`, `Completed`, `Cancelled`) and JS confirmation prompts.

### Week 2: Pharmacy, Consultations, Billing & Final Polish

- **Phase 5: Medicine Categories & Pharmacy Inventory (Days 8–9)**
  - `[ ]` **Task 5.1:** Build `MedicineCategoryController` + Views (`Index`, `Create`, `Edit`) for `medicine_categories`.
  - `[ ]` **Task 5.2:** Build `MedicineController` + Views (`Index`, `Create`, `Edit`) linked to `medicine_categories` with low-stock badges (`StockQuantity <= ReorderLevel`).

- **Phase 6: Doctor Consultations & Prescriptions (Days 10–11)**
  - `[ ]` **Task 6.1:** Build `MedicalRecordController` + Views (`Index`, `Create`, `Details`) linked to patients, doctors, and appointments.
  - `[ ]` **Task 6.2:** Add `wwwroot/js/prescription-builder.js` for dynamic prescription rows, live subtotal preview, and stock deduction on save.

- **Phase 7: Invoices & Billing (Day 12)**
  - `[ ]` **Task 7.1:** Build `InvoiceController` + Views (`Index`, `Create`, `Details`) with `wwwroot/js/invoice-calculator.js` auto-calculating `ConsultationFee + MedicineTotal - Discount = GrandTotal`.
  - `[ ]` **Task 7.2:** Add **Mark as Paid** workflow and clean `@media print` receipt view on `/Invoice/Details/{id}`.

- **Phase 8: Dashboard, End-to-End Testing & Polish (Days 13–14)**
  - `[ ]` **Task 8.1:** Build `HomeController` + `Views/Home/Index.cshtml` dashboard summary cards and recent activity.
  - `[ ]` **Task 8.2:** Test full end-to-end flow (Patient -> Appointment -> Consultation & Prescription -> Invoice & Payment), fix bugs/validation issues, and verify responsive & print layouts.

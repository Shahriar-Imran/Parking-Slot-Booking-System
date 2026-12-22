# Parkonic — Smart Parking Slot Booking System

**Parkonic** is an ASP.NET Core MVC web application for real-time parking slot discovery, reservation, online payment, QR-coded PDF invoicing, cancellation/refund management, and administrative oversight.

---

## Screenshots

### Home Page
Landing page with hero banner, call-to-action buttons, facility carousel, supported vehicle categories, features overview, and booking workflow.

![Parkonic Home Page](docs/screenshots/01-home.png)

### Slot Availability & Real-Time Selection
Search by date/time and duration, browse expandable parking blocks grouped by vehicle type (`Car`, `Bus`, `Truck`, `ThreeWheeler`, `TwoWheeler`), see live slot counts, and review the sticky booking summary before checkout.

![Slot Availability](docs/screenshots/02-slot-availability.png)

### Authentication (Login & Registration)
ASP.NET Core Identity authentication with email confirmation, password visibility toggle, and forgot/reset password flows.

| Login | Register |
| :---: | :---: |
| ![Login Page](docs/screenshots/03-login.png) | ![Register Page](docs/screenshots/04-register.png) |

### About & Contact
Overview of core platform values alongside contact details, message form, and embedded map.

| About Us | Contact Us |
| :---: | :---: |
| ![About Page](docs/screenshots/05-about.png) | ![Contact Page](docs/screenshots/06-contact.png) |

---

## Key Features

### User Features
- **Account Management:** Register with email confirmation, login with Remember Me, forgot/reset password via email, edit profile (name, email, phone, address, profile picture, password).
- **Slot Discovery:** Search available parking slots by start date/time (up to 4 days in advance) and duration (hours).
- **Real-Time Concurrency Control:** Live slot locking and unlocking via **SignalR** (`/slotHub`), SQL Server row-level locking (`UPDLOCK, HOLDLOCK`), and automatic lock expiration cleanup via a background `HostedService` (`LockCleanupService`).
- **Booking Limits:** Enforces a maximum of **5 slots per user per day**.
- **Online Checkout & Payment:** Integrates with the **SSLCommerz** sandbox payment gateway using a `TempBookings` staging table before committing confirmed bookings.
- **QR-Coded PDF Invoices:** Automatically generates a PDF invoice (`QuestPDF`) with an embedded booking QR code (`QRCoder`), emails it to the user, and displays a printable confirmation page.
- **Booking History & Cancellations:** View upcoming, active, completed, cancelled, and refunded bookings, download/print invoices, and request cancellations under a tiered refund policy.

### Admin Features
- **Admin Dashboard:** View total users, total bookings, total slots, net revenue (gross minus processed refunds), and recent network activity.
- **User & Role Management:** View registered user profiles, assign/remove the `Admin` role (restricted to the main admin), and delete accounts with protection safeguards.
- **Parking Area Management:** Create, edit, and delete parking areas defined by unique `(BlockNumber, VehicleType)` pairs and hourly rates.
- **Slot Management:** Auto-generate and delete individual parking slots assigned to parking areas.
- **Global Booking History:** Filter bookings (`All`, `Pending Cancellation`, `Refunded`, `Expired`) and sort by creation, start, or end times.
- **Cancellation & Refund Processing:** Cancel upcoming bookings administratively (full refund with email notification) or approve/reject user refund requests via the SSLCommerz refund API.
- **Revenue Reports:** Generate custom date-range revenue reports with successful/cancelled booking logs, block-wise revenue breakdown, and one-click client-side PDF export (`html2pdf.js`).

---

## Refund Policy

User-initiated cancellations are only allowed before the booking start time and follow a tiered deduction schedule:

| Time Remaining Before Start | Refund Percentage | Deduction |
| --- | :---: | :---: |
| 24+ hours | 90% | 10% |
| 12 – 24 hours | 75% | 25% |
| 6 – 12 hours | 50% | 50% |
| 1 – 6 hours | 25% | 75% |
| Less than 1 hour | 0% | No refund |

Admin-initiated cancellations grant a **100% refund**.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| Framework | ASP.NET Core MVC (`.NET 9.0`) |
| ORM & Database | Entity Framework Core 9, SQL Server |
| Authentication | ASP.NET Core Identity (cookie-based, confirmed email required) |
| Real-Time Updates | SignalR (`/slotHub`) + `BackgroundService` (`LockCleanupService`) |
| Payments | SSLCommerz (Sandbox API) |
| PDF & QR Generation | QuestPDF (Community license), QRCoder, html2pdf.js |
| Email | `System.Net.Mail` (SMTP) |
| Frontend | Razor Views, Bootstrap 5, Font Awesome 6, SweetAlert2, custom CSS/JS |

---

## Project Structure

```text
ParkingSystem/
├── Controllers/
│   ├── AccountController.cs     # Registration, login, email confirm, profile, password reset, MyBookings
│   ├── AdminController.cs       # Dashboard, users, areas, slots, booking history, refunds, revenue reports
│   ├── BookingController.cs     # Checkout, daily limit checks, cancellation requests & emails
│   ├── HomeController.cs        # Home, About, Contact, Privacy, Error pages
│   ├── PaymentController.cs     # SSLCommerz initiation, success/fail/cancel callbacks, QR & PDF invoice email
│   └── SlotController.cs        # Availability search, SignalR LockSlot/UnlockSlot, CheckMyLocks
├── Hubs/
│   └── SlotHub.cs               # SignalR hub broadcasting live slot status updates
├── Models/
│   ├── ApplicationDbContext.cs  # EF Core DbContext extending IdentityDbContext<ApplicationUser>
│   ├── ApplicationUser.cs       # Custom user model (FullName, Address, ProfileImage, etc.)
│   ├── ParkingArea.cs           # Block number, vehicle type, hourly rate
│   ├── ParkingSlot.cs           # Individual slot linked to a ParkingArea
│   ├── Booking.cs               # Confirmed booking, payment refs, cancellation/refund tracking
│   ├── BookingSlot.cs           # Many-to-many join between Booking and ParkingSlot
│   ├── SlotLock.cs              # Temporary hold locks with expiration timestamps
│   ├── TempBooking.cs           # Pre-payment staging record keyed by TransactionId
│   ├── VehicleType.cs           # Enum: Car, Bus, Truck, ThreeWheeler, TwoWheeler
│   └── ...                      # View/request/response models (LockRequest, SslRefundResponse, etc.)
├── Services/
│   ├── EmailSender.cs           # SMTP email helper
│   ├── InvoiceService.cs        # QuestPDF invoice generator with embedded QR code
│   └── LockCleanupService.cs    # Hosted background service purging expired SlotLocks
├── ViewModels/                  # Dashboard, revenue report, slot availability, auth view models
├── Views/                       # Razor views grouped by controller + Shared/_Layout.cshtml
├── Migrations/                  # EF Core SQL Server migrations
├── wwwroot/                     # Static assets (css/site.css, js/slot.js, images, lib)
├── docs/screenshots/            # README UI screenshots
├── Program.cs                   # DI registration, middleware pipeline, role/admin seeding
└── appsettings.json             # SQL Server connection string & logging configuration
```

---

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server / SQL Server Express
- (Optional) `dotnet-ef` CLI tool (`dotnet tool install --global dotnet-ef`)
- (Optional) SSLCommerz sandbox account & SMTP app password for testing payments and emails

### Setup & Run

1. **Clone the repository**
   ```bash
   git clone https://github.com/Shahriar-Imran/Parking-Slot-Booking-System.git
   cd Parking-Slot-Booking-System
   ```

2. **Configure the database connection**

   Update `ConnectionStrings:DefaultConnection` in `appsettings.json` to match your SQL Server instance:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=<YOUR_SERVER>\\SQLEXPRESS;Initial Catalog=ParkingSystem;Integrated Security=True;Trust Server Certificate=True"
     }
   }
   ```

3. **Restore packages and apply migrations**
   ```bash
   dotnet restore
   dotnet ef database update
   ```

4. **Run the application**
   ```bash
   dotnet run
   ```
   By default (see `Properties/launchSettings.json`), the app runs at:
   - HTTP: `http://localhost:5274`
   - HTTPS: `https://localhost:7114` (required by default for the SSLCommerz callback URLs)

5. **Seeded Admin Account**

   On first startup, `Program.cs` ensures the `Admin` role exists and seeds a default admin user if not already present. Configure or move the seeded admin email/password, SMTP credentials, and SSLCommerz store credentials out of source code (e.g., into `dotnet user-secrets` or environment variables) before deploying or sharing publicly.

---

## Notes & Known Caveats

Before running in a shared or production environment, be aware of a few areas that need hardening:
- Move hardcoded SMTP credentials, SSLCommerz store ID/password, callback URLs, and seeded admin credentials into configuration / User Secrets / environment variables.
- Add `[Authorize]` and ownership checks to account/booking/confirmation endpoints, and remove `[AllowAnonymous]` from `AdminController.RevenueReport`.
- Recompute payment totals server-side in `PaymentController.ProcessPayment` and verify payment callbacks against SSLCommerz's validation API.
- `wwwroot/js/slot.js` is currently referenced in both `_Layout.cshtml` and `Availability.cshtml`; loading it only on the availability page avoids duplicate SignalR connections and polling.
- `AdminController.RejectRefund` redirects to `ManageBookings` (rename to `BookingHistory`), and `EditSlot` needs `ViewBag.Areas` populated with a valid display field.
- The Contact Us form is currently front-end only (displays a SweetAlert confirmation without sending a message).

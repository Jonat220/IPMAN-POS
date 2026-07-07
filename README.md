# 🏪 IPMAN POS

A modern **Point of Sale (POS)** and **Inventory Management System** developed using **C#, WPF, Entity Framework Core, and SQL Server**.

Designed to help supermarkets efficiently manage products, inventory, sales, users, and reports through a clean and intuitive desktop application.

---

## 📸 System Modules

- 🔐 Authentication & Role-Based Login
- 📊 Dashboard
- 📦 Product Management
- 🗂 Category Management
- 📥 Inventory Management
- 🛒 Point of Sale (POS)
- 🧾 Receipt Generation
- 👥 User Management
- 📈 Reports
- 📜 Sales History

---

## ✨ Key Features

- Secure Login
- Password Hashing & Salting
- Role-Based Access Control
- Barcode Product Lookup
- Inventory Stock Movements
- Low Stock Monitoring
- Professional Receipt Generation
- Sales Reporting
- Dashboard Analytics
- Soft Delete Support
- Duplicate Validation
- User Session Management

---

## 🛠 Technologies Used

- C#
- WPF (.NET)
- Entity Framework Core
- SQL Server
- Dependency Injection
- LINQ
- XAML

---

## 🏗 Architecture

The application follows a layered architecture.

```
Presentation (WPF)
        │
Application Layer
        │
Infrastructure Layer
        │
Domain Layer
        │
SQL Server Database
```

---

## 📷 Screenshots

> Screenshots will be added here.

Suggested screenshots:

- Login
- Dashboard
- Product Management
- Inventory
- POS
- Receipt
- Reports

---

## 🚀 Getting Started

### Clone Repository

```bash
git clone https://github.com/YOUR_USERNAME/IPMAN-POS.git
```

### Open

Open the solution in Visual Studio 2022.

### Restore Packages

Restore NuGet packages.

### Configure Database

Update the SQL Server connection string inside:

```
appsettings.json
```

### Run Migrations

```
Update-Database
```

### Run Application

Press **F5**

---

## 📂 Project Structure

```
IPMAN.POS.UI
IPMAN.Application
IPMAN.Domain
IPMAN.Infrastructure
```

---

## 👨‍💻 Author

**Jonathan Baah**

---

## 📄 License

This project is for educational and portfolio purposes.

---

## ⭐ Future Improvements

- Supplier Management
- Customer Management
- Barcode Label Printing
- Multiple Payment Methods
- Backup & Restore
- Cloud Synchronization
- Multi-Branch Support

# OnlineStoreManager

Готовая WPF-информационная система на C# для управления продажами интернет-магазина с цифровыми и физическими товарами. Данные хранятся в Microsoft SQL Server.

## Что входит

- WPF GUI: товары, клиенты, заказы, позиции заказа, оплата и доставка.
- Учет цифровых товаров со ссылкой на скачивание.
- Учет физических товаров с остатками, весом и обязательной доставкой.
- SQL Server схема с ограничениями, индексами, триггером и представлением.
- Seed-данные для быстрой проверки.
- Инструкция по развертыванию: `docs/DEPLOYMENT.md`.

## Быстрый старт

```powershell
sqlcmd -S localhost -E -i .\database\01_CreateDatabase.sql
sqlcmd -S localhost -E -i .\database\02_SeedData.sql
dotnet run --project .\OnlineStoreManager\OnlineStoreManager.csproj
```

При необходимости измените строку подключения в `OnlineStoreManager\appsettings.json`.

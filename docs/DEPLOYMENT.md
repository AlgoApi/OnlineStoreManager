# Развертывание OnlineStoreManager

## Требования

- Windows 10/11 или Windows Server.
- .NET Desktop Runtime 10 или SDK 10.
- Microsoft SQL Server Express/Developer/Standard.
- Доступная учетная запись SQL Server с правом создать базу данных.

## Создание базы данных

Выполните скрипты из папки `database` в SQL Server Management Studio или через `sqlcmd`:

```powershell
sqlcmd -S localhost -E -i .\database\01_CreateDatabase.sql
sqlcmd -S localhost -E -i .\database\02_SeedData.sql
```

Или используйте готовый PowerShell-скрипт:

```powershell
.\scripts\Deploy-Database.ps1 -Server localhost
```

Скрипт `01_CreateDatabase.sql` создает базу `OnlineStoreManager`, таблицы, связи, ограничения, индексы, триггер обновления товара и представление `dbo.vOrderDetails`.

## Настройка приложения

Строка подключения находится в:

```text
OnlineStoreManager\appsettings.json
```

По умолчанию используется Windows-аутентификация:

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=OnlineStoreManager;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Для SQL-аутентификации замените строку, например:

```text
Server=localhost;Database=OnlineStoreManager;User Id=store_user;Password=your_password;TrustServerCertificate=True;
```

## Сборка и запуск

```powershell
dotnet restore
dotnet build .\OnlineStoreManager.slnx
dotnet run --project .\OnlineStoreManager\OnlineStoreManager.csproj
```

Для публикации исполняемого приложения:

```powershell
dotnet publish .\OnlineStoreManager\OnlineStoreManager.csproj -c Release -r win-x64 --self-contained false
```

Или:

```powershell
.\scripts\Publish-App.ps1
```

Готовые файлы будут в `OnlineStoreManager\bin\Release\net10.0-windows\win-x64\publish`.

## Основные сценарии

- Вкладка `Товары`: создание цифровых и физических товаров. Для цифровых указывается ссылка на файл, для физических - остаток и вес.
- Вкладка `Клиенты`: ведение клиентской базы.
- Вкладка `Заказы и доставка`: создание заказа из корзины, списание остатков физических товаров, фиксация оплаты и статусов доставки.

Если в заказе есть физический товар, приложение требует адрес доставки и включает доставочный статус. Для полностью цифрового заказа доставка помечается как `Не требуется`.

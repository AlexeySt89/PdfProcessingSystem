# PDF Processing System

Система обработки PDF-документов, состоящая из двух микросервисов: API Gateway и Background Worker. Взаимодействие между сервисами реализовано через RabbitMQ.

## Стек технологий

- .NET 8 (ASP.NET Core Web API, Worker Service)
- PostgreSQL — хранение метаданных и результатов обработки
- RabbitMQ — брокер сообщений
- PdfPig — библиотека для извлечения текста из PDF
- Docker / Docker Compose — контейнеризация всех сервисов

## API Endpoints

**POST /api/documents** — загрузка PDF-файла

**GET /api/documents** — список всех документов

**GET /api/documents/{id}** — текстовое содержимое PDF

## Статусная модель документа

Uploaded → Processing → Completed / Failed

## Примечания

- Для PDF без текстового слоя (сканы) извлечение текста невозможно
- При необходимости библиотеку парсинга можно заменить без изменения архитектуры
- Система поддерживает горизонтальное масштабирование Worker-сервисов

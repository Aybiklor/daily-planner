# Ежедневник

ASP.NET Core 9, PostgreSQL и Caddy.

На VPS с установленными Docker и Docker Compose:

```bash
cp .env.example .env
nano .env
docker compose up -d --build
```

В `.env` задайте длинный случайный `POSTGRES_PASSWORD`. Для HTTPS укажите
`DOMAIN=planner.example.com` и направьте A-запись домена на IP VPS. Откройте
порты 80 и 443 в firewall. Caddy получит сертификат автоматически.
Если домена пока нет, оставьте `DOMAIN=:80` и откройте `http://IP_VPS`.
Если порт 80 занят при локальном запуске, задайте `HTTP_PORT=8080`
и откройте `http://localhost:8080`.
Если порт 443 занят другим сервисом, задайте `DOMAIN=planner.example.com:8443`
и `HTTPS_PORT=8443` в `.env`, откройте порт 8443 и используйте адрес
`https://planner.example.com:8443`. Порт 80 нужен Caddy для сертификата.

После запуска зарегистрируйте аккаунт в браузере. Данные PostgreSQL и ключи
авторизации хранятся в Docker volumes и переживают пересоздание контейнеров.
Команды обновления: `git pull && docker compose up -d --build`.
Состояние сервисов: `docker compose ps`; логи: `docker compose logs -f app`.

При переносе существующего volume PostgreSQL пароль в `.env` должен совпадать
с паролем этой базы. Настройки базы описаны в
[документации](daily-planner/Database/README.md).

## Админка

Откройте `/admin` на том же домене, где работает ежедневник. В таблицах
пользователей, задач и спринтов ссылка «Изменить» открывает форму записи.
После изменения имени или электронной почты пользователю потребуется войти заново.

Чтобы выдать доступ существующему аккаунту, после запуска обновлённого
приложения откройте консоль PostgreSQL:

```bash
docker compose exec postgres psql -U postgres -d daily_planner
```

Подставьте адрес зарегистрированного аккаунта вместо `admin@example.com`:

```sql
UPDATE users SET is_admin = true WHERE email = 'admin@example.com' RETURNING id, email;
```

Войдите под этим аккаунтом через обычную форму входа и откройте `/admin`. Чтобы
отозвать доступ, выполните ту же команду с `is_admin = false`. Изменение
проверяется при каждом открытии раздела и действует уже в текущем сеансе.

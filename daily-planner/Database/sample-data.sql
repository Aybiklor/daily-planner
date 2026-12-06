-- Optional demo data. Safe to run more than once.

INSERT INTO sprints (name, description, start_date, end_date, status)
SELECT 'Запуск личного кабинета', 'Демонстрационный спринт из макета', DATE '2026-12-02', DATE '2026-12-18', 'active'
WHERE NOT EXISTS (
    SELECT 1 FROM sprints
    WHERE name = 'Запуск личного кабинета'
      AND start_date = DATE '2026-12-02'
);

INSERT INTO tasks (title, description, due_at, priority, status, sprint_id)
SELECT demo.title, demo.description, demo.due_at, demo.priority, demo.status, s.id
FROM (
    VALUES
        ('Согласовать макет дашборда', 'Уточнить финальный вариант главной страницы', TIMESTAMPTZ '2026-12-06 10:30:00+03', 'high', 'in_progress'),
        ('Подготовить структуру спринта', 'Собрать и распределить задачи', TIMESTAMPTZ '2026-12-06 14:00:00+03', 'high', 'open'),
        ('Ответить на письма команде', 'Разобрать входящие вопросы', TIMESTAMPTZ '2026-12-06 16:00:00+03', 'medium', 'open'),
        ('Собрать обратную связь', 'Подготовить короткий опрос', TIMESTAMPTZ '2026-12-06 17:30:00+03', 'low', 'open'),
        ('Подготовить отчёт по метрикам', 'Сводка показателей спринта', TIMESTAMPTZ '2026-12-14 18:00:00+03', 'medium', 'open')
) AS demo(title, description, due_at, priority, status)
LEFT JOIN sprints s
    ON s.name = 'Запуск личного кабинета'
   AND s.start_date = DATE '2026-12-02'
WHERE NOT EXISTS (
    SELECT 1 FROM tasks t
    WHERE t.title = demo.title
      AND t.due_at = demo.due_at
);

-- Existing tasks that were in progress become open; completed tasks stay completed.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'ck_tasks_status'
          AND conrelid = to_regclass('public.tasks')
          AND pg_get_constraintdef(oid) LIKE '%in_progress%'
    ) THEN
        UPDATE tasks SET status = 'open' WHERE status = 'in_progress';
        ALTER TABLE tasks DROP CONSTRAINT ck_tasks_status;
        ALTER TABLE tasks ADD CONSTRAINT ck_tasks_status CHECK (status IN ('open', 'done'));
    END IF;
END $$;

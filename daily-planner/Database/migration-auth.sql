-- The previous schema had shared, ownerless records. Remove those tables once.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'tasks')
       AND NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = 'public' AND table_name = 'tasks' AND column_name = 'user_id') THEN
        DROP TABLE tasks;
        DROP TABLE IF EXISTS sprints;
    END IF;
END $$;

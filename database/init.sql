DO
$$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_catalog.pg_roles WHERE rolname = 'mall_app') THEN
        CREATE ROLE mall_app LOGIN PASSWORD 'mall_app_123';
    ELSE
        ALTER ROLE mall_app WITH LOGIN PASSWORD 'mall_app_123';
    END IF;
END
$$;

SELECT 'CREATE DATABASE mall_store OWNER mall_app'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'mall_store')
\gexec

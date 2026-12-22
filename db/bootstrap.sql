-- Prepares an empty database for the server: the extension PostGIS and the role of the application.
-- This is the only script that needs an administrator. It can run again without harm.
--
--   TAXI_DB_APP_PASSWORD=<password of the role> psql -d <database> -f db/bootstrap.sql
--
-- The application and its migrations connect as taxi_app, which is not a superuser.

\set ON_ERROR_STOP on
\getenv app_password TAXI_DB_APP_PASSWORD
\if :{?app_password}
\else
DO $$ BEGIN RAISE EXCEPTION 'TAXI_DB_APP_PASSWORD is not set'; END $$;
\endif

SET client_min_messages = warning;

CREATE EXTENSION IF NOT EXISTS postgis;

SELECT 'CREATE ROLE taxi_app'
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'taxi_app')
\gexec

ALTER ROLE taxi_app
    LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS
    PASSWORD :'app_password';

-- CREATE lets the migrations make one schema per module.
GRANT CONNECT, CREATE, TEMPORARY ON DATABASE :"DBNAME" TO taxi_app;

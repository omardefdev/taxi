# The image of the database runs this once, when the volume is empty. The one step that needs an administrator.
set -eu
TAXI_DB_APP_PASSWORD="$(cat /run/secrets/database/application)" \
  psql --no-psqlrc --quiet --username "${POSTGRES_USER:-postgres}" --dbname "$POSTGRES_DB" --file /taxi/bootstrap.sql

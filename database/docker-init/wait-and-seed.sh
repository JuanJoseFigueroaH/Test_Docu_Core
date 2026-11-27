#!/bin/bash
set -e

echo "=== DocuCore Seed: Starting ==="

SQL_HOST="${SQL_HOST:-docucore-sqlserver}"
SQL_PORT="${SQL_PORT:-1433}"
SQL_USER="${SQL_USER:-sa}"
SQL_PASSWORD="${SQL_PASSWORD:-DocuCore_Pass123!}"
SQL_DATABASE="${SQL_DATABASE:-DocuCore}"

echo "Verifying SQL Server connectivity..."
/opt/mssql-tools/bin/sqlcmd \
    -S "${SQL_HOST},${SQL_PORT}" \
    -U "$SQL_USER" \
    -P "$SQL_PASSWORD" \
    -d "$SQL_DATABASE" \
    -C \
    -Q "SELECT 'DocuCore database ready, tables: ' + CAST(COUNT(*) AS VARCHAR) FROM sys.tables" \
    -b || {
    echo "ERROR: Cannot connect to DocuCore database."
    exit 1
}

echo ""
echo "=== Applying SQL objects and seed data ==="
/opt/mssql-tools/bin/sqlcmd \
    -S "${SQL_HOST},${SQL_PORT}" \
    -U "$SQL_USER" \
    -P "$SQL_PASSWORD" \
    -d "$SQL_DATABASE" \
    -C \
    -i /docker-init/init-db.sql \
    -b

RESULT=$?
if [ $RESULT -eq 0 ]; then
    echo ""
    echo "=== DocuCore Seed: Complete ==="
    exit 0
else
    echo "ERROR: Failed to apply SQL objects (exit code: $RESULT)."
    exit 1
fi

#!/usr/bin/env bash

if [[ $# -lt 1 ]]; then
  echo "Использование: $0 <сервис>"
  exit 1
fi

service="$1"

dotnet test "$service"/Tests/"$service".IntegrationTests/"$service".IntegrationTests.csproj -c Release  \
    --logger "trx;LogFileName=integration.trx" \
    --results-directory tests/"$service"

dotnet test "$service"/Tests/"$service".UnitTests/"$service".UnitTests.csproj -c Release \
    --logger "trx;LogFileName=unit.trx" \
    --results-directory tests/"$service"

dotnet test "$service"/Tests/"$service".WebTests/"$service".WebTests.csproj -c Release \
    --logger "trx;LogFileName=web.trx" \
    --results-directory tests/"$service"

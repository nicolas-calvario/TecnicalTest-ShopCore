FROM mcr.microsoft.com/mssql/server:2022-latest

USER root

COPY scripts/entrypoint.sh /usr/src/app/entrypoint.sh
COPY scripts/configure-db.sh /usr/src/app/configure-db.sh
COPY scripts/init-shopcore.sql /usr/src/app/init-shopcore.sql

RUN sed -i 's/\r$//' /usr/src/app/entrypoint.sh \
    && sed -i 's/\r$//' /usr/src/app/configure-db.sh \
    && chmod 755 /usr/src/app/entrypoint.sh \
    && chmod 755 /usr/src/app/configure-db.sh \
    && chmod 644 /usr/src/app/init-shopcore.sql \
    && chown -R mssql:root /usr/src/app

ENTRYPOINT ["/usr/src/app/entrypoint.sh"]
# Build context: src/AmeSensible.Site/
FROM node:24-alpine AS build
WORKDIR /app
RUN npm install -g npm@11
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx ng build --configuration production

FROM nginx:1.29-alpine AS runtime
# config.json is generated at start-up from environment variables (one image for every environment).
COPY docker/40-app-config.sh /docker-entrypoint.d/40-app-config.sh
COPY docker/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist/amesensible/browser /usr/share/nginx/html
RUN chmod +x /docker-entrypoint.d/40-app-config.sh \
    && chown -R nginx:nginx /usr/share/nginx/html
ENV API_UPSTREAM=http://api:8080 \
    KEYCLOAK_UPSTREAM=http://keycloak:8080 \
    PUBLIC_URL=http://amesensible.localhost \
    KEYCLOAK_PUBLIC_URL=http://amesensible.localhost/auth \
    KEYCLOAK_REALM=amesensible \
    KEYCLOAK_CLIENT_ID=amesensible-spa \
    DEFAULT_LATITUDE=50.8466 \
    DEFAULT_LONGITUDE=4.3528
EXPOSE 80

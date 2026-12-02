FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json* ./
RUN npm ci || npm install
COPY . .
# Sitenin canlı adresi: canonical, paylaşım önizlemesi, robots.txt ve sitemap bu adresle üretilir.
ARG SITE_URL=http://localhost:3000
ENV SITE_URL=$SITE_URL VITE_SITE_URL=$SITE_URL
RUN npm run check:i18n && npm run build

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80

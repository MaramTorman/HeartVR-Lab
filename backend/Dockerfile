FROM node:22-slim AS build
WORKDIR /app
RUN apt-get update && apt-get install -y openssl
COPY package*.json ./
RUN npm ci
COPY prisma ./prisma
RUN npx prisma generate

FROM node:22-slim
WORKDIR /app
RUN apt-get update && apt-get install -y openssl
COPY --from=build /app/node_modules ./node_modules
COPY . .
CMD ["sh", "-c", "npx prisma migrate deploy && node prisma/seed.js && node server.js"]

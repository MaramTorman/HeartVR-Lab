
CREATE TYPE "Role" AS ENUM ('STUDENT', 'ADMIN');
CREATE TABLE "User" (
  "id" TEXT NOT NULL, "username" VARCHAR(50) NOT NULL, "email" VARCHAR(255) NOT NULL,
  "passwordHash" VARCHAR(255) NOT NULL, "role" "Role" NOT NULL DEFAULT 'STUDENT',
  "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP, "updatedAt" TIMESTAMP(3) NOT NULL,
  CONSTRAINT "User_pkey" PRIMARY KEY ("id")
);
CREATE UNIQUE INDEX "User_email_key" ON "User"("email");
CREATE TABLE "HeartPart" (
  "id" TEXT NOT NULL, "name" VARCHAR(120) NOT NULL, "partType" VARCHAR(40) NOT NULL,
  "description" TEXT NOT NULL, "function" TEXT NOT NULL, "displayOrder" INTEGER,
  "modelReference" VARCHAR(255),
  "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP, "updatedAt" TIMESTAMP(3) NOT NULL,
  CONSTRAINT "HeartPart_pkey" PRIMARY KEY ("id")
);

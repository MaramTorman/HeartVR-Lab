const { PrismaClient } = require('@prisma/client');
const createApp = require('./src/app');
const { userRepository, heartPartRepository } = require('./src/repositories');

if (!process.env.JWT_SECRET) throw new Error('JWT_SECRET is missing');
const db = new PrismaClient();
const app = createApp({ users: userRepository(db), parts: heartPartRepository(db) });
const port = process.env.PORT || 3000;
app.listen(port, () => console.log(`Server is running on port ${port}`));

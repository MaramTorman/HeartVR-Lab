const jwt = require('jsonwebtoken');
const AppError = require('./errors');

exports.authenticate = (req, res, next) => {
  const [type, token] = (req.headers.authorization || '').split(' ');
  try {
    if (type !== 'Bearer') throw new Error();
    req.user = jwt.verify(token, process.env.JWT_SECRET);
  } catch {
    throw new AppError(401, 'UNAUTHORIZED', 'Please log in');
  }
  next();
};

exports.requireAdmin = (req, res, next) => {
  if (req.user.role !== 'ADMIN') throw new AppError(403, 'FORBIDDEN', 'Admin role required');
  next();
};

exports.errorHandler = (err, req, res, next) => {
  const status = err.status || 500;
  if (status === 500) console.error(err);
  const code = err.code && err.status ? err.code : status === 500 ? 'SERVER_ERROR' : 'INVALID_INPUT';
  res.status(status).json({ error: { code, message: status === 500 ? 'Something went wrong' : err.message } });
};

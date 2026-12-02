-- Выполнять только после регистрации демонстрационных аккаунтов с этими адресами.
-- Пароль назначает сам пользователь через экран регистрации, хеш создаёт сервер.
UPDATE users SET role='owner' WHERE email='owner@example.com';
UPDATE users SET role='seller' WHERE email='seller@example.com';
SELECT id,name,email,role FROM users ORDER BY id;

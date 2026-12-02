-- Диагностические запросы, ничего не изменяют.
SELECT id,name,email,role FROM users ORDER BY id;
SELECT p.id,p.name,p.stock,p.price,p.active FROM products p ORDER BY id;
SELECT o.id,o.created_at,o.status,u.name,SUM(i.quantity*i.unit_price) AS total
FROM orders o JOIN users u ON o.user_id=u.id JOIN order_items i ON i.order_id=o.id
GROUP BY o.id,o.created_at,o.status,u.name ORDER BY o.id;
SELECT o.id,p.name,i.quantity,i.unit_price FROM order_items i
JOIN orders o ON o.id=i.order_id JOIN products p ON p.id=i.product_id ORDER BY o.id,i.id;

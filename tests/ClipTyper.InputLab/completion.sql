SELECT a.name
FROM sys.objects AS a
INNER JOIN sys.columns AS b ON b.object_id = a.object_id
WHERE b.name = 'x';

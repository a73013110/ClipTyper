-- 1. 要結案的案件（同 SP 的 #FinishCases）
IF OBJECT_ID('tempdb..#FinishCases') IS NOT NULL DROP TABLE #FinishCases;

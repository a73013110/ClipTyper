-- 1. 要結案的案件（同 SP 的 #FinishCases）
IF OBJECT_ID('tempdb..#FinishCases') IS NOT NULL DROP TABLE #FinishCases;
SELECT a.FrmNo, a.CaseCode, a.CustCode, a.JudgeDepNo, a.CustFss
INTO #FinishCases
FROM dbo.Frm_CustCase AS a WITH(NOLOCK)
WHERE a.CaseMode = 'Reopen_sys' AND a.FlowOver <> 'Finish';
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'1. 待結案案件 筆數=', @n, N'，耗時ms=', DATEDIFF(MILLISECOND, @t, SYSDATETIME()));
SET @t = SYSDATETIME();

-- 2. 7 日刪除名單 view 本身
SELECT @n = COUNT(*) FROM dbo.vw_DELETED_ENTITYID_LIST_7D;
PRINT CONCAT(N'2. vw_DELETED_ENTITYID_LIST_7D 筆數=', @n, N'，耗時ms=', DATEDIFF(MILLISECOND, @t, SYSDATETIME()));
SET @t = SYSDATETIME();

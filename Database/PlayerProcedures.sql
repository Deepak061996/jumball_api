-- 1. Players Table Creation
CREATE TABLE IF NOT EXISTS `Players` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(150) NOT NULL,
    `ImageUrl` VARCHAR(500) NULL,
    `Year` INT NULL,
    `IsSpecialPlayer` TINYINT(1) DEFAULT 0,
    `JerseyId` INT NULL,
    `Color` VARCHAR(50) NULL,
    `Captain` VARCHAR(255) NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP,
    `UpdatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    UNIQUE KEY `uq_player_name_year_jersey` (`Name`, `Year`, `JerseyId`)
);

DELIMITER $$

-- 2. Insert Player Procedure
DROP PROCEDURE IF EXISTS `sp_InsertPlayer`$$
CREATE PROCEDURE `sp_InsertPlayer`(
    IN p_Name VARCHAR(150),
    IN p_ImageUrl VARCHAR(500),
    IN p_Year INT,
    IN p_IsSpecialPlayer TINYINT(1),
    IN p_JerseyId INT,
    IN p_Color VARCHAR(50),
    IN p_Captain VARCHAR(255)
)
BEGIN
    IF EXISTS (
        SELECT 1 FROM `Players`
        WHERE LOWER(TRIM(`Name`)) = LOWER(TRIM(p_Name))
          AND (`Year` <=> p_Year)
          AND (`JerseyId` <=> p_JerseyId)
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Player with the same name, year, and jersey already exists.';
    ELSE
        INSERT INTO `Players` (`Name`, `ImageUrl`, `Year`, `IsSpecialPlayer`, `JerseyId`, `Color`, `Captain`)
        VALUES (TRIM(p_Name), p_ImageUrl, p_Year, p_IsSpecialPlayer, p_JerseyId, p_Color, p_Captain);
    END IF;
END$$

-- 3. Update Player Procedure
DROP PROCEDURE IF EXISTS `sp_UpdatePlayer`$$
CREATE PROCEDURE `sp_UpdatePlayer`(
    IN p_Id INT,
    IN p_Name VARCHAR(150),
    IN p_ImageUrl VARCHAR(500),
    IN p_Year INT,
    IN p_IsSpecialPlayer TINYINT(1),
    IN p_JerseyId INT,
    IN p_Color VARCHAR(50),
    IN p_Captain VARCHAR(255)
)
BEGIN
    IF EXISTS (
        SELECT 1 FROM `Players`
        WHERE LOWER(TRIM(`Name`)) = LOWER(TRIM(p_Name))
          AND (`Year` <=> p_Year)
          AND (`JerseyId` <=> p_JerseyId)
          AND `Id` <> p_Id
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Another player with the same name, year, and jersey already exists.';
    ELSE
        UPDATE `Players`
        SET `Name` = TRIM(p_Name),
            `ImageUrl` = COALESCE(p_ImageUrl, `ImageUrl`),
            `Year` = p_Year,
            `IsSpecialPlayer` = p_IsSpecialPlayer,
            `JerseyId` = p_JerseyId,
            `Color` = p_Color,
            `Captain` = p_Captain,
            `UpdatedAt` = CURRENT_TIMESTAMP
        WHERE `Id` = p_Id;
    END IF;
END$$

-- 4. Player Pagination Procedure
DROP PROCEDURE IF EXISTS `sp_GetPlayersPaginated`$$
CREATE PROCEDURE `sp_GetPlayersPaginated`(
    IN p_Page INT,
    IN p_Limit INT,
    IN p_Search VARCHAR(150)
)
BEGIN
    DECLARE v_Offset INT;
    SET v_Offset = (p_Page - 1) * p_Limit;

    -- 1. Total matching records count
    SELECT COUNT(*) AS TotalCount
    FROM `Players`
    WHERE (p_Search IS NULL OR p_Search = '' OR `Name` LIKE CONCAT('%', p_Search, '%'));

    -- 2. Paginated players list
    SELECT `Id`, `Name`, `ImageUrl`, `Year`, `IsSpecialPlayer`, `JerseyId`, `Color`, `Captain`, `CreatedAt`, `UpdatedAt`
    FROM `Players`
    WHERE (p_Search IS NULL OR p_Search = '' OR `Name` LIKE CONCAT('%', p_Search, '%'))
    ORDER BY `Id` DESC
    LIMIT p_Limit OFFSET v_Offset;
END$$


-- 5. Delete Player Procedure
DROP PROCEDURE IF EXISTS `sp_DeletePlayer`$$
CREATE PROCEDURE `sp_DeletePlayer`(
    IN p_Id INT
)
BEGIN
    DECLARE v_ImageUrl VARCHAR(500);

    SELECT `ImageUrl` INTO v_ImageUrl
    FROM `Players`
    WHERE `Id` = p_Id
    LIMIT 1;
    IF NOT EXISTS (SELECT 1 FROM `Players` WHERE `Id` = p_Id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Player not found.';
    ELSE
        DELETE FROM `Players` WHERE `Id` = p_Id;
        SELECT v_ImageUrl AS `ImageUrl`;
    END IF;
END$$

DELIMITER ;
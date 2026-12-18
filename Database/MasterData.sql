-- 1. Countries
CREATE TABLE IF NOT EXISTS `Countries` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(100) NOT NULL,
    `Code` VARCHAR(10) NULL
);

INSERT INTO `Countries` (`Id`, `Name`, `Code`) VALUES
(1, 'India', 'IN'),
(2, 'United States', 'US'),
(3, 'United Kingdom', 'GB'),
(4, 'Australia', 'AU'),
(5, 'Canada', 'CA');

-- 2. SkillLevels
CREATE TABLE IF NOT EXISTS `SkillLevels` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(50) NOT NULL
);

INSERT INTO `SkillLevels` (`Id`, `Name`) VALUES
(1, 'Beginner'),
(2, 'Intermediate'),
(3, 'Advanced'),
(4, 'Professional');

-- 3. Positions
CREATE TABLE IF NOT EXISTS `Positions` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(50) NOT NULL
);

INSERT INTO `Positions` (`Id`, `Name`) VALUES
(1, 'Forward'),
(2, 'Midfielder'),
(3, 'Defender'),
(4, 'Goalkeeper');

-- 4. StylesOfPlay
CREATE TABLE IF NOT EXISTS `StylesOfPlay` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(100) NOT NULL
);

INSERT INTO `StylesOfPlay` (`Id`, `Name`) VALUES
(1, 'Attacking'),
(2, 'Defensive'),
(3, 'Possession'),
(4, 'Counter-Attack');

-- 5. WorldCups
CREATE TABLE IF NOT EXISTS `WorldCups` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(100) NOT NULL
);

INSERT INTO `WorldCups` (`Id`, `Name`) VALUES
(1, 'FIFA World Cup 2026'),
(2, 'FIFA World Cup 2030');

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_GetAllCountries` $$
CREATE PROCEDURE `sp_GetAllCountries`()
BEGIN
    SELECT `Id`, `Name`, `Code` FROM `Countries` ORDER BY `Name` ASC;
END $$

DROP PROCEDURE IF EXISTS `sp_GetAllSkillLevels` $$
CREATE PROCEDURE `sp_GetAllSkillLevels`()
BEGIN
    SELECT `Id`, `Name` FROM `SkillLevels` ORDER BY `Id` ASC;
END $$

DROP PROCEDURE IF EXISTS `sp_GetAllPositions` $$
CREATE PROCEDURE `sp_GetAllPositions`()
BEGIN
    SELECT `Id`, `Name` FROM `Positions` ORDER BY `Name` ASC;
END $$

DROP PROCEDURE IF EXISTS `sp_GetAllStylesOfPlay` $$
CREATE PROCEDURE `sp_GetAllStylesOfPlay`()
BEGIN
    SELECT `Id`, `Name` FROM `StylesOfPlay` ORDER BY `Name` ASC;
END $$

DROP PROCEDURE IF EXISTS `sp_GetAllWorldCups` $$
CREATE PROCEDURE `sp_GetAllWorldCups`()
BEGIN
    SELECT `Id`, `Name` FROM `WorldCups` ORDER BY `Name` ASC;
END $$



DROP PROCEDURE IF EXISTS `sp_GetAllMasterData` $$
CREATE PROCEDURE `sp_GetAllMasterData`()
BEGIN
    SELECT `Id`, `Name`, `Code` FROM `Countries` ORDER BY `Name` ASC;
    SELECT `Id`, `Name` FROM `SkillLevels` ORDER BY `Id` ASC;
    SELECT `Id`, `Name` FROM `Positions` ORDER BY `Name` ASC;
    SELECT `Id`, `Name` FROM `StylesOfPlay` ORDER BY `Name` ASC;
    SELECT `Id`, `Name` FROM `WorldCups` ORDER BY `Name` ASC;
END $$




 
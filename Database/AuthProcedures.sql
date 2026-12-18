-- 1. Users Table (Auth + Profile fields ek saath)
CREATE TABLE IF NOT EXISTS `Users` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `FullName` VARCHAR(150) NOT NULL,
    `Email` VARCHAR(150) NOT NULL DEFAULT '',
    `Phone` VARCHAR(20) NULL,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `IsVerify` TINYINT(1) NOT NULL DEFAULT 0,
    `OtpCode` VARCHAR(10) NULL,
    `OtpExpiryTime` DATETIME NULL,
    `SecurityStamp` VARCHAR(100) NULL,
    `ProfileImage` VARCHAR(255) NULL,
    `Country` VARCHAR(100) NULL,
    `SkillLevel` VARCHAR(50) NULL,
    `Position` VARCHAR(50) NULL,
    `StyleOfPlay` VARCHAR(100) NULL,
    `WorldCup` VARCHAR(100) NULL,
    `CreatedAt` DATETIME DEFAULT CURRENT_TIMESTAMP
);

DELIMITER $$

-- 2. Get User By Email or Phone (Duplicate check, OTP Verify, Login)

DROP PROCEDURE IF EXISTS `sp_GetUserByEmailOrPhone`$$
CREATE PROCEDURE `sp_GetUserByEmailOrPhone`(
    IN p_EmailOrPhone VARCHAR(150)
)
BEGIN
    SELECT * FROM Users WHERE Email = p_EmailOrPhone OR Phone = p_EmailOrPhone
    LIMIT 1;
END$$

-- 3. Insert New User (Registration)
DROP PROCEDURE IF EXISTS `sp_RegisterUser`$$
CREATE PROCEDURE `sp_RegisterUser`(
    IN p_FullName VARCHAR(150),
    IN p_Email VARCHAR(150),
    IN p_Phone VARCHAR(20),
    IN p_PasswordHash VARCHAR(255),
    IN p_OtpCode VARCHAR(10),
    IN p_OtpExpiryTime DATETIME
)
BEGIN
    INSERT INTO Users (FullName, Email, Phone, PasswordHash, OtpCode, OtpExpiryTime)
    VALUES (p_FullName, p_Email, p_Phone, p_PasswordHash, p_OtpCode, p_OtpExpiryTime);
END$$


-- 4. Update User OTP (For OTP Verification)
DROP PROCEDURE IF EXISTS `sp_UpdateUserOtp`$$
CREATE PROCEDURE `sp_UpdateUserOtp`(
    IN p_UserId INT,
    IN p_OtpCode VARCHAR(10),
    IN p_OtpExpiryTime DATETIME
)
BEGIN
    UPDATE Users
    SET OtpCode = p_OtpCode, OtpExpiryTime = p_OtpExpiryTime
    WHERE Id = p_UserId;
END$$


-- 5. Register User OTP Verification (Update IsVerify)
DROP PROCEDURE IF EXISTS `sp_RegisterUserOtp`$$
CREATE PROCEDURE `sp_RegisterUserOtp`(
    IN p_UserId INT,
    IN p_OtpCode VARCHAR(10),
    IN p_SecurityStamp VARCHAR(100)
)
BEGIN
    UPDATE Users
    SET IsVerify = 1, OtpCode = NULL, OtpExpiryTime = NULL,
     SecurityStamp = p_SecurityStamp
    WHERE Id = p_UserId AND OtpCode = p_OtpCode;
END$$
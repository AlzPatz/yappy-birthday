<?php
/*
	function CheckIPFlooding($db, $ip, $datetime_now) 
	{
		$datetime_now->getTimestamp();

		$onlyrow = "ONLYROW";

		//Check for any IP... in case of IP cycling. Doesn't record, just fails. 0.5 second check
		$query_ipcheck = "
	        SELECT
	            time_last_attempt
	        FROM ipfloodingtracking_single
	        WHERE
	            row = :row_name_one
	        ";

	    $queryparams_ipcheck = array(
	        ':row_name_one' => $onlyrow
	        );

	   	try 
	    { 
	        // These two statements run the query against your database table. 
	        $stmt_checkip = $db->prepare($query_ipcheck); 
	        $result_checkip = $stmt_checkip->execute($queryparams_ipcheck); 
	    } 
	    catch(PDOException $ex) 
	    { 
	        echo "INCORRECT_CODE (REAL ERROR 0)";
	        die();
	    }  

	    $row_checkip = $stmt_checkip->fetch();
	    if($row_checkip)
	    {
	        //ROW is found found, so we check the time of last attempt compared to now
	        $time_last = strtotime($row_checkip['time_last_attempt']);
	        $time_now = strtotime($datetime_now->format('Y-m-d H:i:s'));
	        $delta = $time_now - $time_last;

	        if($delta < 0.5) {
	            //Attempt too fast
	            //Update last time attempted
	            $strdate = $datetime_now->format('Y-m-d H:i:s');
	            $query_updateiptime = "
	            UPDATE ipfloodingtracking_single
	            SET time_last_attempt = :time, caught_flooding = 1
	            WHERE row= :row";
	            $query_params = array(
	                ':time' => $strdate,
	                ':row' => $onlyrow
	            );
	            try 
	            { 
	                // Execute the query to create the user 
	                $stmt = $db->prepare($query_updateiptime); 
	                $result = $stmt->execute($query_params ); 
	            } 
	            catch(PDOException $ex) 
	            { 
	                echo "INCORRECT_CODE (REAL ERROR -2)";
	                die();
	            }
	            //Fail as this is flood request
	            echo "INCORRECT_CODE";
	            die();
	        }
	        else {
	            //OK (just update the table with the latest login time)
	            //Update last time attempted
	            $strdate = $datetime_now->format('Y-m-d H:i:s');
	            $query_updateiptime = "
	            UPDATE ipfloodingtracking_single
	            SET time_last_attempt = :time
	            WHERE row= :row";
	            $query_params = array(
	                ':time' => $strdate,
	                ':row' => $$onlyrow
	            );
	            try 
	            { 
	                // Execute the query to create the user 
	                $stmt = $db->prepare($query_updateiptime); 
	                $result = $stmt->execute($query_params); 
	            } 
	            catch(PDOException $ex) 
	            { 
	                echo "INCORRECT_CODE (REAL ERROR -3)";
	                echo $ex->getMessage();
	                die();
	            }
	        }
	    }
	    else 
	    {
	        //ROW not found, so we add a row
	        $query_insertnewiptime = "
	        INSERT INTO ipfloodingtracking_single(
	            row,
	            time_last_attempt
	        ) VALUES (
	            :row,
	            :time_last
	        )
	        ";
	        $queryparams_ipcheck = array(
	            ':row' => $onlyrow,
	            ':time_first' => $datetime_now->format('Y-m-d H:i:s')
	            );

	        try 
	        { 
	            // Execute the query to create the user 
	            $stmt = $db->prepare($query_insertnewiptime); 
	            $result = $stmt->execute($queryparams_ipcheck); 
	        } 
	        catch(PDOException $ex) 
	        { 
	            echo "INCORRECT_CODE (REAL ERROR -4)";
	            die();
	        } 
	    }

		//Check for specific IP (2 second blocking... retaining IP if found)
	    $query_ipcheck = "
	        SELECT
	            time_last_attempt
	        FROM ipfloodingtracking
	        WHERE
	            ip = :ip
	        ";

	    $queryparams_ipcheck = array(
	        ':ip' => $ip
	        );

	    try 
	    { 
	        // These two statements run the query against your database table. 
	        $stmt_checkip = $db->prepare($query_ipcheck); 
	        $result_checkip = $stmt_checkip->execute($queryparams_ipcheck); 
	    } 
	    catch(PDOException $ex) 
	    { 
	        echo "INCORRECT_CODE (REAL ERROR 1)";
	        die();
	    }  

	    $row_checkip = $stmt_checkip->fetch();
	    if($row_checkip)
	    {
	        //IP address found, so we check the time of last attempt compared to now
	        $time_last = strtotime($row_checkip['time_last_attempt']);
	        $time_now = strtotime($datetime_now->format('Y-m-d H:i:s'));
	        $delta = $time_now - $time_last;

	        if($delta < 2) {
	            //Attempt too fast
	            //Update last time attempted
	            //Note we are not updating trust values on floods from IPs. Just in case is innocent somehow
	            $strdate = $datetime_now->format('Y-m-d H:i:s');
	            $query_updateiptime = "
	            UPDATE ipfloodingtracking
	            SET time_last_attempt = :time, caught_flooding = 1
	            WHERE ip= :ip";
	            $query_params = array(
	                ':time' => $strdate,
	                ':ip' => $ip
	            );
	            try 
	            { 
	                // Execute the query to create the user 
	                $stmt = $db->prepare($query_updateiptime); 
	                $result = $stmt->execute($query_params ); 
	            } 
	            catch(PDOException $ex) 
	            { 
	                echo "INCORRECT_CODE (REAL ERROR 2)";
	                die();
	            }
	            //Fail as this is flood request
	            echo "INCORRECT_CODE";
	            die();
	        }
	        else {
	            //OK (just update the ip table with the latest login time)
	            //Update last time attempted
	            $strdate = $datetime_now->format('Y-m-d H:i:s');
	            $query_updateiptime = "
	            UPDATE ipfloodingtracking
	            SET time_last_attempt = :time
	            WHERE ip= :ip";
	            $query_params = array(
	                ':time' => $strdate,
	                ':ip' => $ip
	            );
	            try 
	            { 
	                // Execute the query to create the user 
	                $stmt = $db->prepare($query_updateiptime); 
	                $result = $stmt->execute($query_params); 
	            } 
	            catch(PDOException $ex) 
	            { 
	                echo "INCORRECT_CODE (REAL ERROR 3)";
	                echo $ex->getMessage();
	                die();
	            }
	        }
	    }
	    else 
	    {
	        //IP not found, so we add a row
	        $query_insertnewiptime = "
	        INSERT INTO ipfloodingtracking(
	            ip,
	            time_first_attempt,
	            time_last_attempt,
	            caught_flooding
	        ) VALUES (
	            :ip,
	            :time_first,
	            :time_last,
	            0
	        )
	        ";
	        $queryparams_ipcheck = array(
	            ':ip' => $ip,
	            ':time_first' => $datetime_now->format('Y-m-d H:i:s'),
	            ':time_last' => $datetime_now->format('Y-m-d H:i:s')
	            );

	        try 
	        { 
	            // Execute the query to create the user 
	            $stmt = $db->prepare($query_insertnewiptime); 
	            $result = $stmt->execute($queryparams_ipcheck); 
	        } 
	        catch(PDOException $ex) 
	        { 
	            echo "INCORRECT_CODE (REAL ERROR 4)";
	            die();
	        } 
	    }
	}
*/